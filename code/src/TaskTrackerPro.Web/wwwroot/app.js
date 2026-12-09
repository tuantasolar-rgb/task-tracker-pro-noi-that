// Task Tracker Pro: Web thợ (V1): xem + cập nhật việc, KHÔNG tạo việc mới.
// Ảnh nén ngay trên máy (canvas → JPEG ≤ 1 MB) trước khi gửi: đúng quy tắc ảnh V1.
const MAX_PHOTO = 1024 * 1024;
const api = (p, opts) => fetch(p, opts).then(async r => {
  const j = await r.json().catch(() => ({}));
  if (!r.ok) throw new Error(j.error || ('Lỗi ' + r.status));
  return j;
});
const $ = s => document.querySelector(s);
let currentUser = null, currentTask = null, pendingPhotoKind = 2;
// V1.2: Dashboard web: detailReturn nhớ màn quay về sau drill-down.
let detailReturn = 'today';
let allUsers = [], allProjects = [];
let lastTasks = { title: 'Danh sách việc', query: '' };
let dashFilter = { projectId: '', assigneeId: '', range: 'last4weeks', from: '', to: '' };
// V1.3: Kho web (chỉ xem): bộ lọc tồn kho + dòng kết quả kiểm tra tồn sau khi báo thiếu.
let invFilter = { search: '', group: '', status: '' };
let stockNote = '';
// V2: Báo giá/Hợp đồng/Gantt trên Web: CHỈ XEM. Bộ lọc báo giá (giai đoạn pipeline
// hiện bằng ô chọn, không vẽ 5 cột) + dự án Gantt đang chọn.
let quoteFilter = { stage: '', status: '', search: '' };
let ganttProjectId = '';

function esc(s) { return String(s ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c])); }

// V2: chỉ Quản lý mới xem được báo giá/hợp đồng/BOM (thợ không thấy giá/BOM/hợp đồng —
// ẩn hẳn tab, API chặn 403 làm backstop). Gantt thì thợ vẫn thấy (chỉ việc của mình).
function isManager() {
  const u = allUsers.find(x => x.id === currentUser);
  return u?.role === 'Quản lý';
}

function syncManagerTabs() {
  const m = isManager();
  $('#tabQuotes').hidden = !m;
  $('#tabContracts').hidden = !m;
  // Đang ở màn Báo giá/Hợp đồng mà đổi sang thợ thì về Việc hôm nay.
  if (!m && (!$('#quotesView').hidden || !$('#contractsView').hidden)) showToday();
}

// V1.3: số lượng tối đa 2 thập phân, bỏ số 0 thừa: 2 → "2", 20,5 → "20.5".
function fmtQty(q) { const n = Math.round(q * 100) / 100; return String(n); }

async function loadUsers() {
  const users = await api('/api/users');
  allUsers = users;
  $('#userPicker').innerHTML = users.map(u => `<option value="${u.id}">${esc(u.name)}: ${esc(u.role)}</option>`).join('');
  $('#fAssignee').innerHTML = '<option value="">Tất cả người làm</option>' +
    users.map(u => `<option value="${u.id}">${esc(u.name)}</option>`).join('');
  currentUser = users[0]?.id;
  $('#userPicker').value = currentUser;
  syncManagerTabs();
  $('#userPicker').onchange = e => {
    currentUser = +e.target.value;
    syncManagerTabs();
    loadToday();
    if (!$('#dashboardView').hidden) loadDashboard();
    if (!$('#quotesView').hidden) loadQuotes();
    if (!$('#contractsView').hidden) loadContracts();
    if (!$('#ganttView').hidden) loadGantt();
  };
}

// Unslop pass details: tab Chi tiết mờ đi khi chưa chọn việc (bấm lúc đó vốn không có phản hồi gì).
function updateDetailTab() { $('#tabDetail').classList.toggle('disabled', !currentTask); }

// V1.2 P-8: các màn V1 giữ nguyên bố cục 1 cột, nút chính dính đáy 56px (đã đúng từ V1:
// nút chính trong chi tiết việc nằm trong .sticky-primary cao 56px): chỉ thêm hàm chuyển
// màn dùng chung để Dashboard / danh sách drill-down quay về đúng chỗ.
function showToday() {
  $('#detailView').hidden = true; $('#dashboardView').hidden = true; $('#tasksView').hidden = true; $('#inventoryView').hidden = true; $('#quotesView').hidden = true; $('#contractsView').hidden = true; $('#ganttView').hidden = true;
  $('#todayView').hidden = false;
  $('#tabDetail').classList.remove('active'); $('#tabDashboard').classList.remove('active'); $('#tabInventory').classList.remove('active'); $('#tabQuotes').classList.remove('active'); $('#tabContracts').classList.remove('active'); $('#tabGantt').classList.remove('active'); $('#tabToday').classList.add('active');
  loadToday();
}

function taskCard(t) {
  const overdue = t.overdue ? `<p class="meta overdue">Quá hạn: hạn ${esc(t.dueDate)}</p>` : `<p class="meta">Hạn ${esc(t.dueDate)}</p>`;
  return `<article class="task-card" data-id="${t.id}">
    <h3>${esc(t.title)}</h3>
    ${t.isSample ? '<span class="chip sample">MẪU</span>' : ''}
    <p class="sub">${esc(t.code)}, ${esc(t.project)}: ${esc(t.location)}</p>
    <span class="chip ${['Moi','DangLam','ChoNghiemThu','HoanThanh','Huy'][t.statusId]}">${esc(t.status)}</span>
    <p class="meta">${esc(t.assignee)}, Checklist ${t.checklistPercent}%</p>${overdue}
    ${t.hasMaterialShortage ? '<p class="meta" style="color:#F59E0B">Thiếu vật tư</p>' : ''}
    <div class="progress"><div style="width:${t.checklistPercent}%"></div></div>
    <div class="actions">
      ${t.statusId === 0 ? `<button class="secondary" data-act="start">Bắt đầu</button>` : ''}
      <button class="secondary" data-act="photo">Chụp ảnh</button>
      ${t.statusId === 1 ? `<button class="primary" data-act="submit">Gửi nghiệm thu</button>` : ''}
      <button class="secondary" data-act="open">Chi tiết</button>
    </div></article>`;
}

async function loadToday() {
  const d = await api(`/api/today?userId=${currentUser}`);
  $('#statOverdue').querySelector('.num').textContent = d.overdue.length;
  $('#statToday').querySelector('.num').textContent = d.today.length;
  $('#statWaiting').querySelector('.num').textContent = d.waiting.length;
  const group = (title, items) => items.length
    ? `<h3>${title}</h3>` + items.map(taskCard).join('') : '';
  // F6: hiện đủ 4 nhóm: Quá hạn / Hôm nay / Sắp tới / Chờ nghiệm thu (kể cả hạn xa).
  $('#taskList').innerHTML =
    group('Quá hạn', d.overdue) + group('Hôm nay', d.today) +
    group('Sắp tới (1–3 ngày)', d.upcoming) + group('Chờ nghiệm thu', d.waiting)
    || '<p class="muted">Chưa có việc nào hôm nay.</p>';
}

function showDetail(t) {
  currentTask = t;
  updateDetailTab();
  // V1.3-8: dòng kết quả kiểm tra tồn sau khi báo thiếu: hiện 1 lần rồi xóa.
  const note = stockNote; stockNote = '';
  $('#todayView').hidden = true; $('#dashboardView').hidden = true; $('#tasksView').hidden = true; $('#inventoryView').hidden = true; $('#quotesView').hidden = true; $('#contractsView').hidden = true; $('#ganttView').hidden = true;
  $('#detailView').hidden = false;
  $('#tabToday').classList.remove('active'); $('#tabDashboard').classList.remove('active'); $('#tabDetail').classList.add('active'); $('#tabInventory').classList.remove('active'); $('#tabQuotes').classList.remove('active'); $('#tabContracts').classList.remove('active'); $('#tabGantt').classList.remove('active');
  const photos = kind => t.photos.filter(p => p.kind === kind).map(p =>
    `<figure><img src="${esc(p.url)}" alt="Ảnh ${esc(p.kind)}"><figcaption>${esc(p.kind)}, ${esc(p.takenAt)}, ${esc(p.by)}${p.isSample ? ', Ảnh mẫu: giữ chỗ' : ''}</figcaption></figure>`).join('');
  const warnSau = t.statusId === 1 && !t.photos.some(p => p.kind === 'Sau')
    ? '<p class="warn">Chưa có ảnh sau khi xong: chụp ít nhất 1 ảnh rồi gửi nghiệm thu.</p>' : '';
  const warnTruoc = t.statusId === 1 && t.stageId === 5 && !t.photos.some(p => p.kind === 'Trước')
    ? '<p class="warn">Việc ẩn (thi công thô) chưa có ảnh Trước khi lấp.</p>' : '';
  $('#detailBody').innerHTML = `
    <div class="task-card"><h3>${esc(t.title)}</h3>
      ${t.isSample ? '<span class="chip sample">MẪU</span>' : ''}
      <p class="sub">${esc(t.code)}, ${esc(t.project)}: ${esc(t.location)}</p>
      <span class="chip ${['Moi','DangLam','ChoNghiemThu','HoanThanh','Huy'][t.statusId]}">${esc(t.status)}</span>
      <p class="meta">${esc(t.assignee)}, Giao: ${esc(t.assigner)}, Hạn ${esc(t.dueDate)}, ${esc(t.stage)}</p>
      <div class="progress"><div style="width:${t.checklistPercent}%"></div></div>
      <p class="meta">Checklist ${t.checklistPercent}%</p></div>
    <div class="task-card"><h3>Checklist</h3>
      ${t.checklist.map(c => `<label class="check"><input type="checkbox" data-item="${c.id}" ${c.isDone ? 'checked' : ''}> ${esc(c.title)}</label>`).join('') || '<p class="muted">Chưa có bước nào.</p>'}</div>
    <div class="task-card"><h3>Ảnh tiến độ</h3>
      <h4>Trước</h4><div class="photo-grid">${photos('Trước')}</div>
      <button class="secondary" data-photo-kind="0">Chụp ảnh Trước</button>
      <h4>Trong</h4><div class="photo-grid">${photos('Trong')}</div>
      <button class="secondary" data-photo-kind="1">Chụp ảnh Trong</button>
      <h4>Sau</h4><div class="photo-grid">${photos('Sau')}</div>
      <button class="secondary" data-photo-kind="2">Chụp ảnh Sau</button>
      ${warnSau}${warnTruoc}</div>
    <div class="task-card"><h3>Vật tư</h3>
      ${t.materials.map(m => `<p class="meta">${esc(m.name)} x${m.quantity} ${esc(m.unit)}: ${esc(m.status)}</p>`).join('') || '<p class="muted">Chưa có vật tư.</p>'}
      <label>Tên vật tư</label><input type="text" id="matName">
      <label>Số lượng</label><input type="number" id="matQty" value="1" min="1">
      <button class="secondary" id="reportShortage">Báo thiếu vật tư</button>
      ${note ? `<p class="meta" style="color:#0E7490">${esc(note)}</p>` : ''}</div>
    ${t.statusId === 2 || t.statusId === 3 ? `<div class="task-card"><h3>Nghiệm thu</h3>
      ${t.approvals.map(a => `<p class="meta">${a.approved ? 'Duyệt' : 'Trả lại sửa'}: ${esc(a.by)}, ${esc(a.at)}${a.reason ? ', ' + esc(a.reason) : ''}</p>`).join('') || '<p class="muted">Chưa có quyết định.</p>'}
      ${t.hasAcceptance && isManager() ? '<button class="secondary" id="acceptancePdfBtn">Tải biên bản nghiệm thu (PDF)</button>' : ''}</div>` : ''}
    <div class="sticky-primary">
      ${t.statusId === 0 ? '<button class="primary" id="primaryBtn">Bắt đầu làm</button>'
        : t.statusId === 1 ? '<button class="primary" id="primaryBtn">Gửi nghiệm thu</button>'
        : t.statusId === 3 ? '<button class="secondary" id="primaryBtn">Mở lại việc</button>' : ''}
    </div>`;
  bindDetail();
}

function bindDetail() {
  const t = currentTask;
  document.querySelectorAll('#detailBody input[type=checkbox]').forEach(cb =>
    cb.onchange = async () => {
      try { await api(`/api/tasks/${t.id}/checklist`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ itemId: +cb.dataset.item, done: cb.checked }) }); }
      catch (e) { alert(e.message); cb.checked = !cb.checked; }
    });
  document.querySelectorAll('#detailBody [data-photo-kind]').forEach(b =>
    b.onclick = () => { pendingPhotoKind = +b.dataset.photoKind; $('#photoInput').click(); });
  const rs = $('#reportShortage');
  if (rs) rs.onclick = async () => {
    const name = $('#matName').value.trim();
    if (!name) return alert('Nhập tên vật tư trước.');
    try {
      const r = await api(`/api/tasks/${t.id}/material`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ name, quantity: +$('#matQty').value || 1, unit: '', shortage: true }) });
      // V1.3-8: kết quả kiểm tra tồn ngay sau khi báo thiếu (từ /api/tasks/{id}/material).
      if (r.stock) {
        stockNote = (r.stock.found && r.stock.stock > 0)
          ? `Kho còn ${fmtQty(r.stock.stock)} ${r.stock.unit}: quản lý sẽ xuất kho cho việc này.`
          : 'Kho đã hết: đã đưa vào danh sách Cần mua.';
      }
      alert('Đã báo thiếu vật tư.' + (stockNote ? '\n' + stockNote : ''));
      openTask(t.id);
    }
    catch (e) { alert(e.message); }
  };
  const pb = $('#primaryBtn');
  if (pb) pb.onclick = async () => {
    try {
      // F3: gửi body rỗng tường minh để request luôn có Content-Length: 0.
      if (t.statusId === 0) await api(`/api/tasks/${t.id}/start`, { method: 'POST', body: '' });
      else if (t.statusId === 1) await api(`/api/tasks/${t.id}/submit`, { method: 'POST', body: '' });
      else if (t.statusId === 3) await api(`/api/tasks/${t.id}/reopen`, { method: 'POST', body: '' });
      await loadToday(); openTask(t.id);
    } catch (e) { alert(e.message); }
  };
  // V2-7: tải biên bản nghiệm thu PDF (chỉ Quản lý, chỉ khi đã có biên bản).
  const ap = $('#acceptancePdfBtn');
  if (ap) ap.onclick = () => downloadFile(`/api/tasks/${t.id}/acceptance.pdf?userId=${currentUser}`);
}

async function openTask(id) {
  const t = await api(`/api/tasks/${id}`);
  showDetail(t);
}

// Nén ảnh trên máy trước khi gửi: canvas → JPEG, giảm chất lượng/kích thước tới khi ≤ 1 MB.
function compressImage(file) {
  return new Promise((resolve, reject) => {
    const img = new Image();
    img.onload = () => {
      let scale = 1, quality = 0.85;
      const canvas = document.createElement('canvas');
      const step = () => {
        const w = Math.max(320, Math.round(img.width * scale));
        const h = Math.round(img.height * (w / img.width));
        canvas.width = w; canvas.height = h;
        canvas.getContext('2d').drawImage(img, 0, 0, w, h);
        canvas.toBlob(b => {
          if (!b) return reject(new Error('Không nén được ảnh.'));
          if (b.size <= MAX_PHOTO || (quality <= 0.4 && scale <= 0.25)) return resolve(b);
          if (quality > 0.4) quality -= 0.15; else scale *= 0.6;
          step();
        }, 'image/jpeg', quality);
      };
      step();
    };
    img.onerror = () => reject(new Error('Không đọc được ảnh.'));
    img.src = URL.createObjectURL(file);
  });
}

$('#photoInput').addEventListener('change', async e => {
  const file = e.target.files[0];
  e.target.value = '';
  if (!file || !currentTask) return;
  try {
    const blob = await compressImage(file);
    const data = await new Promise(res => { const r = new FileReader(); r.onload = () => res(r.result.split(',')[1]); r.readAsDataURL(blob); });
    await api(`/api/tasks/${currentTask.id}/photo`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ kind: pendingPhotoKind, data }) });
    alert('Đã lưu ảnh.');
    openTask(currentTask.id);
  } catch (err) { alert(err.message); }
});

document.addEventListener('click', async e => {
  const btn = e.target.closest('[data-act]');
  if (!btn) return;
  const card = btn.closest('.task-card');
  const id = +card.dataset.id;
  const act = btn.dataset.act;
  try {
    if (act === 'start') { await api(`/api/tasks/${id}/start`, { method: 'POST', body: '' }); loadToday(); }
    else if (act === 'submit') { await api(`/api/tasks/${id}/submit`, { method: 'POST', body: '' }); loadToday(); }
    // V1.2: mở chi tiết từ màn nào thì nút "Về" quay lại màn đó.
    else if (act === 'open') { detailReturn = !$('#tasksView').hidden ? 'tasks' : (!$('#dashboardView').hidden ? 'dashboard' : 'today'); openTask(id); }
    else if (act === 'photo') { detailReturn = !$('#tasksView').hidden ? 'tasks' : (!$('#dashboardView').hidden ? 'dashboard' : 'today'); currentTask = await api(`/api/tasks/${id}`); pendingPhotoKind = 2; $('#photoInput').click(); }
  } catch (err) { alert(err.message); }
});

$('#backBtn').onclick = () => {
  $('#detailView').hidden = true;
  $('#tabDetail').classList.remove('active');
  if (detailReturn === 'dashboard') showDashboard();
  else if (detailReturn === 'tasks') showTasksList(lastTasks.title, lastTasks.query);
  else showToday();
};
$('#tabToday').onclick = () => showToday();
$('#tabDashboard').onclick = () => showDashboard();
$('#tabDetail').onclick = () => { if (currentTask) showDetail(currentTask); };
$('#tabInventory').onclick = () => showInventory();
// V2: 3 tab mới (Báo giá/Hợp đồng chỉ Quản lý: tab đã ẩn với thợ ở syncManagerTabs).
$('#tabQuotes').onclick = () => showQuotes();
$('#tabContracts').onclick = () => showContracts();
$('#tabGantt').onclick = () => showGantt();
$('#qStage').onchange = e => { quoteFilter.stage = e.target.value; loadQuotes(); };
$('#qStatus').onchange = e => { quoteFilter.status = e.target.value; loadQuotes(); };
$('#qSearch').oninput = e => { quoteFilter.search = e.target.value.trim(); loadQuotes(); };
$('#gProject').onchange = e => { ganttProjectId = e.target.value; loadGantt(); };
$('#invSearch').oninput = e => { invFilter.search = e.target.value.trim(); loadInventory(); };
$('#invGroup').onchange = e => { invFilter.group = e.target.value; loadInventory(); };
$('#invStatus').onchange = e => { invFilter.status = e.target.value; loadInventory(); };
$('#tasksBackBtn').onclick = () => { $('#tasksView').hidden = true; showDashboard(); };

// ---------- V1.2: Dashboard web (S7): V1.2-6 ----------
// Cùng 6 biểu đồ, cùng thứ tự BĐ1..BĐ6, cùng bộ lọc như desktop; bố cục 1 cột duy nhất.
// Biểu đồ vẽ bằng CSS thuần (div thanh ngang/dọc theo tỉ lệ), không thêm thư viện JS.
// Drill-down dùng màn danh sách việc (showTasksList, dùng lại taskCard) và màn chi tiết
// đã có: không tạo màn mới ngoài Dashboard. Web không có màn S4 tổng quan dự án nên
// BĐ5 bấm hàng → danh sách việc của dự án đó (không phải S4).

function dashQuery() {
  const q = new URLSearchParams({ userId: currentUser, range: dashFilter.range });
  if (dashFilter.projectId) q.set('projectId', dashFilter.projectId);
  if (dashFilter.assigneeId) q.set('assigneeId', dashFilter.assigneeId);
  if (dashFilter.range === 'custom') {
    if (dashFilter.from) q.set('from', dashFilter.from);
    if (dashFilter.to) q.set('to', dashFilter.to);
  }
  return q.toString();
}

function filterSummaryText() {
  const p = dashFilter.projectId ? (allProjects.find(x => String(x.id) === dashFilter.projectId)?.name || 'Dự án') : 'Tất cả';
  const a = dashFilter.assigneeId ? (allUsers.find(x => String(x.id) === dashFilter.assigneeId)?.name || 'Người làm') : 'Tất cả';
  const r = { thisweek: 'Tuần này', last4weeks: '4 tuần qua', last8weeks: '8 tuần qua', custom: 'Tùy chọn' }[dashFilter.range] || '4 tuần qua';
  return `${p}, ${a}, ${r}`;
}

function showDashboard() {
  $('#todayView').hidden = true; $('#detailView').hidden = true; $('#tasksView').hidden = true; $('#inventoryView').hidden = true; $('#quotesView').hidden = true; $('#contractsView').hidden = true; $('#ganttView').hidden = true;
  $('#dashboardView').hidden = false;
  $('#tabToday').classList.remove('active'); $('#tabDetail').classList.remove('active'); $('#tabInventory').classList.remove('active'); $('#tabQuotes').classList.remove('active'); $('#tabContracts').classList.remove('active'); $('#tabGantt').classList.remove('active'); $('#tabDashboard').classList.add('active');
  loadDashboard();
}

function dashCard(title, desc, inner) {
  return `<section class="dash-card"><h3>${esc(title)}</h3><p class="desc">${esc(desc)}</p>${inner}</section>`;
}
const dashEmpty = '<p class="muted">Chưa có việc nào để thống kê.</p>';
const dashNoData = '<p class="muted">Không có dữ liệu theo bộ lọc hiện tại.</p>';
const dashErr = `<p class="warn">Không tải được dữ liệu: Thử lại</p><button class="secondary dash-retry">Thử lại</button>`;

function barRows(rows, max, valHtml, drill) {
  // rows: [{label, value, cls, drillAttrs}]: thanh ngang, rộng theo tỉ lệ với giá trị lớn nhất.
  return rows.map(r => {
    const w = max > 0 ? Math.round(r.value / max * 100) : 0;
    const attrs = drill ? `data-drill="${drill}" ${r.drillAttrs || ''}` : '';
    return `<button type="button" class="bar-row" ${attrs}><span class="bar-label">${esc(r.label)}</span>` +
      `<span class="bar-track"><span class="bar-fill ${r.cls || ''}" style="display:block;width:${w}%"></span></span>` +
      `<span class="bar-value">${valHtml(r)}</span></button>`;
  }).join('');
}

function fmtDateLocal(iso) {
  const d = new Date(iso + 'T00:00:00');
  return `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}`;
}
function addDaysIso(iso, n) {
  const d = new Date(iso + 'T00:00:00');
  d.setDate(d.getDate() + n);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}
function todayIso() {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

function renderDashboard(d) {
  $('#filterSummary').textContent = filterSummaryText();
  // Dòng trạng thái nhỏ: "Dữ liệu tính tới HH:MM hôm nay, Đã lưu trên máy".
  const at = new Date(d.computedAt);
  const hhmm = `${String(at.getHours()).padStart(2, '0')}:${String(at.getMinutes()).padStart(2, '0')}`;
  $('#dashStatus').textContent = `Dữ liệu tính tới ${hhmm} hôm nay, Đã lưu trên máy`;
  // V1.2-5: dữ liệu mẫu được tính vào dashboard: chip MẪU như các màn khác.
  $('#dashSample').innerHTML = d.hasActiveSampleBatch
    ? '<span class="chip sample">MẪU</span> <span class="muted small">Đang hiển thị dữ liệu mẫu</span>' : '';
  // V1.2-5: DB trống → 6 thẻ "Chưa có việc nào để thống kê." + nút "+ Tạo việc đầu tiên".
  $('#dashCreateFirst').hidden = !d.isEmpty;
  if (d.isEmpty) {
    $('#dashCards').innerHTML = [
      ['Việc mở theo trạng thái', 'Còn bao nhiêu việc đang mở, ở trạng thái nào?'],
      ['Quá hạn theo người', 'Ai đang quá tải vì quá hạn?'],
      ['Hoàn thành mỗi tuần', 'Tuần này đội làm xong bao nhiêu, so với các tuần trước?'],
      ['Việc chờ nghiệm thu', 'Việc nào đang chờ duyệt, chờ bao lâu rồi?'],
      ['Tiến độ theo dự án', 'Dự án nào trễ, dự án nào sắp xong?'],
      ['Vật tư báo thiếu', 'Vật tư nào đang thiếu, thiếu bao nhiêu?'],
    ].map(([t, s]) => dashCard(t, s, dashEmpty)).join('');
    return;
  }
  // BĐ1: việc mở theo trạng thái (không tính Hủy: API đã loại).
  const max1 = Math.max(0, ...d.byStatus.map(s => s.count));
  const b1 = d.byStatus.length ? barRows(
    d.byStatus.map(s => ({ label: s.status, value: s.count, cls: '', drillAttrs: `data-status="${s.statusId}"` })),
    max1, r => `${r.value} <span class="pct">(${d.openTotal ? Math.round(r.value / d.openTotal * 100) : 0}%)</span>`, 'status') : dashNoData;
  // BĐ2: quá hạn theo người: cột quá hạn đỏ #EF4444.
  const max2 = Math.max(0, ...d.overdueByPerson.map(p => p.count));
  const b2 = d.overdueByPerson.length ? barRows(
    d.overdueByPerson.map(p => ({ label: p.name, value: p.count, cls: 'red', drillAttrs: `data-user="${p.userId}"` })),
    max2, r => `${r.value}`, 'overduePerson') : dashNoData;
  // BĐ3: hoàn thành mỗi tuần: cột đứng, 8 tuần, tuần 0 vẫn hiện cột thấp.
  const max3 = Math.max(0, ...d.completedByWeek.map(w => w.count));
  const b3 = d.completedByWeek.length ? `<div class="cols">` + d.completedByWeek.map(w => {
    const h = max3 > 0 ? Math.max(4, Math.round(w.count / max3 * 110)) : 4;
    return `<button type="button" class="col-btn" data-drill="week" data-from="${w.weekStart}" data-to="${addDaysIso(w.weekStart, 6)}">` +
      `<span class="col-count">${w.count}</span><span class="col-bar" style="height:${h}px"></span>` +
      `<span class="col-label">${fmtDateLocal(w.weekStart)}</span></button>`;
  }).join('') + `</div>` : dashNoData;
  // BĐ4: việc chờ nghiệm thu: số lớn + tối đa 5 dòng, vàng nếu chờ quá 3 ngày.
  const b4 = d.waitingTotal > 0
    ? `<div class="big-num">${d.waitingTotal}</div>` + (d.waitingTop.length ? d.waitingTop.map(w =>
        `<button type="button" class="wait-row" data-drill="task" data-id="${w.taskId}">${esc(w.title)}<br>` +
        `<span class="wait-days${w.tooLong ? ' long' : ''}">${esc(w.project)}, Chờ ${w.daysWaiting} ngày</span></button>`).join('') : dashNoData)
    : dashNoData;
  // BĐ5: tiến độ theo dự án: thanh cyan #06B6D4 + % + số quá hạn đỏ.
  // Web không có màn S4 tổng quan dự án: bấm hàng → danh sách việc của dự án đó.
  const b5 = d.byProject.length ? d.byProject.map(p =>
    `<button type="button" class="prog-row" data-drill="project" data-id="${p.projectId}">` +
    `<span class="prog-head"><span>${esc(p.name)}</span><span class="prog-pct">${p.percent}%` +
    (p.overdueCount > 0 ? `, <span class="prog-overdue">Quá hạn ${p.overdueCount}</span>` : '') +
    `</span></span><span class="prog-track"><span class="prog-fill" style="display:block;width:${p.percent}%"></span></span></button>`).join('') : dashNoData;
  // BĐ6: vật tư báo thiếu: cột ngang, tối đa 5 hàng + dòng tóm tắt.
  // V1.3-6: bấm 1 hàng vật tư → tab Kho đã lọc vật tư đó (trước đây → chi tiết việc).
  const max6 = Math.max(0, ...d.shortages.map(s => s.count));
  const b6 = d.shortages.length
    ? barRows(d.shortages.map(s => ({ label: s.name, value: s.count, cls: 'yellow', drillAttrs: `data-name="${esc(s.name)}"` })),
        max6, r => `${r.value}`, 'inventory') +
      `<button type="button" class="bar-row" data-drill="shortageList"><span class="bar-label">Tóm tắt</span>` +
      `<span class="bar-value" style="font-weight:400">Đề xuất ${d.materialSummary.proposed}, Đã duyệt ${d.materialSummary.approved}, Thiếu ${d.materialSummary.shortage}</span></button>`
    : dashNoData + `<p class="muted">Đề xuất ${d.materialSummary.proposed}, Đã duyệt ${d.materialSummary.approved}, Thiếu ${d.materialSummary.shortage}</p>`;
  $('#dashCards').innerHTML =
    dashCard('Việc mở theo trạng thái', 'Còn bao nhiêu việc đang mở, ở trạng thái nào?', b1) +
    dashCard('Quá hạn theo người', 'Ai đang quá tải vì quá hạn?', b2) +
    dashCard('Hoàn thành mỗi tuần', 'Tuần này đội làm xong bao nhiêu, so với các tuần trước?', b3) +
    dashCard('Việc chờ nghiệm thu', 'Việc nào đang chờ duyệt, chờ bao lâu rồi?', b4) +
    dashCard('Tiến độ theo dự án', 'Dự án nào trễ, dự án nào sắp xong?', b5) +
    dashCard('Vật tư báo thiếu', 'Vật tư nào đang thiếu, thiếu bao nhiêu?', b6);
}

async function loadDashboard() {
  $('#dashCards').innerHTML = '<p class="muted">Đang tải…</p>';
  try {
    const d = await api('/api/dashboard?' + dashQuery());
    renderDashboard(d);
  } catch (e) {
    // V1.2-5: lỗi tải: giữ tiêu đề thẻ, hiện câu lỗi + nút "Thử lại", không lặng lẽ thành "không có dữ liệu".
    $('#dashCards').innerHTML = [
      ['Việc mở theo trạng thái', 'Còn bao nhiêu việc đang mở, ở trạng thái nào?'],
      ['Quá hạn theo người', 'Ai đang quá tải vì quá hạn?'],
      ['Hoàn thành mỗi tuần', 'Tuần này đội làm xong bao nhiêu, so với các tuần trước?'],
      ['Việc chờ nghiệm thu', 'Việc nào đang chờ duyệt, chờ bao lâu rồi?'],
      ['Tiến độ theo dự án', 'Dự án nào trễ, dự án nào sắp xong?'],
      ['Vật tư báo thiếu', 'Vật tư nào đang thiếu, thiếu bao nhiêu?'],
    ].map(([t, s]) => dashCard(t, s, dashErr)).join('');
  }
}

// Drill-down: bấm 1 thanh/hàng/dòng → danh sách việc đã lọc sẵn / chi tiết việc.
$('#dashCards').addEventListener('click', e => {
  const retry = e.target.closest('.dash-retry');
  if (retry) { loadDashboard(); return; }
  const el = e.target.closest('[data-drill]');
  if (!el) return;
  const drill = el.dataset.drill;
  if (drill === 'status') {
    const s = el.dataset.status;
    showTasksList(`Việc: ${STATUS_NAMES[s] || ''}`, `status=${s}`);
  } else if (drill === 'overduePerson') {
    showTasksList('Việc quá hạn', `overdue=true&assigneeId=${el.dataset.user}`);
  } else if (drill === 'week') {
    showTasksList('Việc hoàn thành', `status=3&completedFrom=${el.dataset.from}&completedTo=${el.dataset.to}`);
  } else if (drill === 'project') {
    showTasksList('Việc của dự án', `projectId=${el.dataset.id}`);
  } else if (drill === 'shortageList') {
    showTasksList('Việc thiếu vật tư', 'materialShortage=true');
  } else if (drill === 'inventory') {
    // V1.3-6: BĐ6 bấm 1 hàng vật tư → tab Kho đã lọc vật tư đó.
    showInventory(el.dataset.name);
  } else if (drill === 'task') {
    detailReturn = 'dashboard';
    openTask(+el.dataset.id);
  }
});

// Màn danh sách việc cho drill-down (dùng lại taskCard; không tạo/sửa việc trên web).
function showTasksList(title, query, notice) {
  lastTasks = { title, query };
  $('#todayView').hidden = true; $('#detailView').hidden = true; $('#dashboardView').hidden = true; $('#inventoryView').hidden = true; $('#quotesView').hidden = true; $('#contractsView').hidden = true; $('#ganttView').hidden = true;
  $('#tasksView').hidden = false;
  $('#tabToday').classList.remove('active'); $('#tabDetail').classList.remove('active'); $('#tabInventory').classList.remove('active'); $('#tabQuotes').classList.remove('active'); $('#tabContracts').classList.remove('active'); $('#tabGantt').classList.remove('active');
  $('#tasksTitle').textContent = title;
  const n = $('#tasksNotice');
  if (notice) { n.textContent = notice; n.hidden = false; } else n.hidden = true;
  $('#tasksList').innerHTML = '<p class="muted">Đang tải…</p>';
  api(`/api/tasks?${query}`).then(d => {
    $('#tasksList').innerHTML = d.items.map(taskCard).join('') || '<p class="muted">Không có việc nào theo bộ lọc này.</p>';
    if (d.total > d.items.length) $('#tasksList').innerHTML += `<p class="muted">Hiện ${d.items.length}/${d.total} việc.</p>`;
  }).catch(err => {
    $('#tasksList').innerHTML = `<p class="warn">Không tải được dữ liệu: ${esc(err.message)}</p><button class="secondary dash-retry" id="tasksRetry">Thử lại</button>`;
    $('#tasksRetry').onclick = () => showTasksList(title, query, notice);
  });
}

// ---------- V1.3: Kho trên Web (chỉ xem): bảng tồn + Cần mua + phiếu kho ----------
// Cùng dữ liệu với desktop, 1 cột dọc. Không tạo phiếu/sửa danh mục/import trên Web.
function showInventory(nameFilter) {
  $('#todayView').hidden = true; $('#detailView').hidden = true; $('#dashboardView').hidden = true; $('#tasksView').hidden = true; $('#quotesView').hidden = true; $('#contractsView').hidden = true; $('#ganttView').hidden = true;
  $('#inventoryView').hidden = false;
  $('#tabToday').classList.remove('active'); $('#tabDetail').classList.remove('active'); $('#tabDashboard').classList.remove('active'); $('#tabQuotes').classList.remove('active'); $('#tabContracts').classList.remove('active'); $('#tabGantt').classList.remove('active'); $('#tabInventory').classList.add('active');
  if (nameFilter !== undefined) {
    invFilter.search = nameFilter;
    $('#invSearch').value = nameFilter;
  }
  loadInventory();
  loadSlips();
}

function invQuery() {
  const q = new URLSearchParams();
  if (invFilter.search) q.set('search', invFilter.search);
  if (invFilter.group) q.set('group', invFilter.group);
  if (invFilter.status) q.set('status', invFilter.status);
  return q.toString();
}

function stockChip(status, statusId) {
  // Vật tư đủ tồn không gắn chip (V1.3-5): chỉ cảnh báo mới gắn chip vàng/đỏ.
  if (statusId === 0) return '<span class="meta">Đủ</span>';
  const cls = statusId === 1 ? 'low' : 'critical';
  return `<span class="chip ${cls}">${esc(status)}</span>`;
}

async function loadInventory() {
  $('#invList').innerHTML = '<p class="muted">Đang tải…</p>';
  try {
    const d = await api('/api/inventory?' + invQuery());
    $('#invSummary').textContent = `${d.total} vật tư, ${d.low} tồn thấp, ${d.criticalOrOut} nguy cấp/hết hàng`;
    $('#invList').innerHTML = d.items.map(m =>
      `<div class="task-card"><h3>${esc(m.name)}</h3>` +
      `<p class="sub">${esc(m.code)}, ${esc(m.group)}, ${esc(m.unit)}</p>` +
      `<p class="meta">Tồn: ${fmtQty(m.stock)} ${esc(m.unit)}</p>${stockChip(m.status, m.statusId)}</div>`).join('')
      || '<p class="muted">Không có vật tư theo bộ lọc hiện tại.</p>';
    const needs = await api('/api/inventory/needs');
    $('#invNeedsCard').hidden = needs.length === 0;
    $('#invNeeds').innerHTML = needs.map(n => {
      const tasks = n.tasks.map(t => esc(t.title)).join(', ') + (n.moreTaskCount > 0 ? ` (+${n.moreTaskCount} việc nữa)` : '');
      return `<p class="meta">${esc(n.name)}: thiếu ${fmtQty(n.totalQuantity)} ${esc(n.unit)}, ${tasks}</p>`;
    }).join('');
  } catch (e) {
    $('#invList').innerHTML = `<p class="warn">Không tải được dữ liệu kho: ${esc(e.message)}</p>`;
  }
}

async function loadSlips() {
  try {
    const d = await api('/api/slips');
    $('#invSlips').innerHTML = d.items.slice(0, 20).map(s =>
      `<p class="meta">${esc(s.code)}, ${esc(s.type)} ${fmtQty(s.quantity)} ${esc(s.unit)} ${esc(s.material)}, ${esc(s.date)}` +
      (s.typeId === 1 ? `, Việc: ${esc(s.task || '')}` : (s.supplier ? `, NCC: ${esc(s.supplier)}` : '')) +
      `, ${esc(s.createdBy)}</p>`).join('') || '<p class="muted">Chưa có phiếu nào.</p>';
  } catch (e) {
    $('#invSlips').innerHTML = `<p class="warn">Không tải được phiếu kho: ${esc(e.message)}</p>`;
  }
}

// V1.2-5: DB trống: nút "+ Tạo việc đầu tiên" mở màn danh sách việc và hiện thông báo.
// Web KHÔNG tạo việc mới: tạo việc mới trên app desktop.
$('#createFirstBtn').onclick = () => showTasksList('Danh sách việc', '', 'Tạo việc mới trên app desktop.');

// Nút "Xuất báo cáo" (tím, dính đáy 56px theo P-8) → tải file PDF từ
// /api/dashboard/export (download, không mở cửa sổ in của trình duyệt).
// Bản PDF chỉ có bảng số liệu, không có hình biểu đồ (ghi ngay dưới nút).
$('#exportBtn').onclick = () => {
  const a = document.createElement('a');
  a.href = '/api/dashboard/export?' + dashQuery();
  document.body.appendChild(a);
  a.click();
  a.remove();
};

// ---------- Drawer lọc Dashboard ----------
async function loadFilterOptions() {
  allProjects = await api('/api/projects');
  $('#fProject').innerHTML = '<option value="">Tất cả dự án</option>' +
    allProjects.map(p => `<option value="${p.id}">${esc(p.name)}</option>`).join('');
}
function syncFilterControls() {
  $('#fProject').value = dashFilter.projectId;
  $('#fAssignee').value = dashFilter.assigneeId;
  $('#fRange').value = dashFilter.range;
  $('#fCustomDates').hidden = dashFilter.range !== 'custom';
  $('#fFrom').value = dashFilter.from;
  $('#fTo').value = dashFilter.to;
}
function openDrawer() {
  syncFilterControls();
  $('#drawerBackdrop').hidden = false;
  $('#filterDrawer').hidden = false;
}
function closeDrawer() {
  $('#drawerBackdrop').hidden = true;
  $('#filterDrawer').hidden = true;
}
function applyFilter(close) {
  $('#filterSummary').textContent = filterSummaryText();
  if (close) closeDrawer();
  loadDashboard();
}
$('#filterBtn').onclick = openDrawer;
$('#drawerBackdrop').onclick = closeDrawer;
$('#fDone').onclick = closeDrawer;
$('#fProject').onchange = e => { dashFilter.projectId = e.target.value; applyFilter(true); };
$('#fAssignee').onchange = e => { dashFilter.assigneeId = e.target.value; applyFilter(true); };
$('#fRange').onchange = e => {
  dashFilter.range = e.target.value;
  if (dashFilter.range === 'custom') {
    // Tùy chọn: mặc định sẵn 4 tuần qua để khoảng luôn hợp lệ, người dùng sửa lại nếu cần.
    if (!dashFilter.from) dashFilter.from = addDaysIso(todayIso(), -27);
    if (!dashFilter.to) dashFilter.to = todayIso();
    syncFilterControls(); // hiện ô Từ ngày–Đến ngày, giữ drawer mở để chọn ngày
  } else {
    dashFilter.from = ''; dashFilter.to = '';
    applyFilter(true);
  }
};
$('#fFrom').onchange = e => { dashFilter.from = e.target.value; loadDashboard(); };
$('#fTo').onchange = e => { dashFilter.to = e.target.value; loadDashboard(); };
$('#fClear').onclick = () => {
  dashFilter = { projectId: '', assigneeId: '', range: 'last4weeks', from: '', to: '' };
  applyFilter(true);
};

// ---------- V2: Báo giá/Hợp đồng/Gantt trên Web: CHỈ XEM ----------
// Cùng dữ liệu với desktop, 1 cột dọc. Không tạo/sửa báo giá, hợp đồng, BOM,
// không chốt/cập nhật baseline trên Web. Thợ không thấy tab Báo giá/Hợp đồng
// (ẩn hẳn: xem syncManagerTabs); Gantt thì thợ chỉ thấy việc của mình.

function quoteStatusChip(status, statusId) {
  const cls = ['Nhap', 'DaGui', 'Duyet', 'TuChoi', 'HetHan'][statusId] || '';
  return `<span class="chip ${cls}">${esc(status)}</span>`;
}

function hideAllForV2() {
  $('#todayView').hidden = true; $('#detailView').hidden = true; $('#dashboardView').hidden = true; $('#tasksView').hidden = true; $('#inventoryView').hidden = true; $('#quotesView').hidden = true; $('#contractsView').hidden = true; $('#ganttView').hidden = true;
  ['tabToday', 'tabDetail', 'tabDashboard', 'tabInventory', 'tabQuotes', 'tabContracts', 'tabGantt'].forEach(t => $('#' + t).classList.remove('active'));
}

function downloadFile(url) {
  const a = document.createElement('a');
  a.href = url;
  document.body.appendChild(a);
  a.click();
  a.remove();
}

function fmtVnd(v) { return Number(v || 0).toLocaleString('vi-VN') + ' đ'; }

async function showQuotes() {
  if (!isManager()) { showToday(); return; }
  hideAllForV2();
  $('#quotesView').hidden = false;
  $('#tabQuotes').classList.add('active');
  $('#quoteDetail').innerHTML = '';
  loadQuotes();
}

async function loadQuotes() {
  $('#quotesList').innerHTML = '<p class="muted">Đang tải…</p>';
  try {
    const q = new URLSearchParams({ userId: currentUser });
    if (quoteFilter.status) q.set('status', quoteFilter.status);
    if (quoteFilter.search) q.set('search', quoteFilter.search);
    // Lọc giai đoạn pipeline: /api/quotes không có tham số stage nên lấy /api/deals
    // để tra giai đoạn của từng báo giá (theo dealId) rồi lọc ở client.
    const [quotes, deals] = await Promise.all([
      api('/api/quotes?' + q.toString()),
      api('/api/deals?userId=' + currentUser),
    ]);
    const stageOf = {};
    deals.forEach(d => stageOf[d.id] = d.stageId);
    let items = quotes.items;
    if (quoteFilter.stage !== '') items = items.filter(x => stageOf[x.dealId] === +quoteFilter.stage);
    const sent = quotes.items.filter(x => [1, 2, 3, 4].includes(x.statusId)).length;
    const approved = quotes.items.filter(x => x.statusId === 2).length;
    const win = sent === 0 ? 0 : Math.round(100 * approved / sent);
    $('#quotesSummary').textContent = `Đã gửi ${sent}, Khách duyệt ${approved}, Tỉ lệ thắng ${win}%`;
    $('#quotesList').innerHTML = items.map(x =>
      `<div class="task-card" data-quote="${x.id}" style="cursor:pointer"><h3>${esc(x.code)}: ${esc(x.customerName)}</h3>` +
      `<p class="sub">${esc(x.projectName)}</p>${quoteStatusChip(x.status, x.statusId)}` +
      `<p class="meta">Tổng cộng: ${fmtVnd(x.grandTotal)}, Ngày báo giá ${esc(x.quoteDate)}, Hiệu lực đến ${esc(x.validUntil)}</p></div>`).join('')
      || '<p class="muted">Không có báo giá theo bộ lọc hiện tại.</p>';
    document.querySelectorAll('#quotesList [data-quote]').forEach(el =>
      el.onclick = () => openQuote(+el.dataset.quote));
  } catch (e) {
    $('#quotesList').innerHTML = `<p class="warn">Không tải được báo giá: ${esc(e.message)}</p>`;
  }
}

async function openQuote(id) {
  try {
    const d = await api(`/api/quotes/${id}?userId=${currentUser}`);
    const q = d.quote;
    const groups = d.groups.map(g => {
      const items = d.items.filter(i => i.groupId === g.id);
      const gt = d.totals.groupTotals.find(x => x.groupId === g.id);
      return `<div class="dash-card"><h3>${esc(g.name)}: ${esc(g.step)}</h3>` +
        items.map(i => `<p class="meta">${esc(i.description)}: ${fmtQty(i.quantity)} ${esc(i.unit)} x ${fmtVnd(i.unitPrice)} = ${fmtVnd(i.amount)} (${esc(i.type)})</p>`).join('') +
        (gt ? `<p class="meta"><b>Tổng nhóm: ${fmtVnd(gt.total)}</b></p>` : '') + `</div>`;
    }).join('');
    $('#quoteDetail').innerHTML = `
      <div class="task-card"><h3>${esc(q.code)}: ${esc(q.customerName)}</h3>
      <p class="sub">${esc(q.projectName)}, Ngày ${esc(q.quoteDate)}, Hiệu lực đến ${esc(q.validUntil)}</p>
      ${quoteStatusChip(q.status, q.statusId)}
      <p class="meta">Tạm tính: ${fmtVnd(d.totals.subtotal)}${d.totals.discount > 0 ? `, Chiết khấu: −${fmtVnd(d.totals.discount)}` : ''}, VAT: ${fmtVnd(d.totals.vat)}</p>
      <p class="meta"><b>Tổng cộng: ${fmtVnd(d.totals.grandTotal)}</b></p>
      ${q.termsText ? `<p class="meta">Điều khoản: ${esc(q.termsText)}</p>` : ''}
      ${d.contract ? `<p class="meta">Hợp đồng: ${esc(d.contract.code)}</p>` : ''}
      <div class="actions">
        <button class="secondary" id="quotePdfBtn">Tải PDF báo giá</button>
        <button class="secondary" id="quoteBomBtn">Định mức vật tư (BOM)</button>
        <button class="secondary" id="quoteCloseBtn">Đóng chi tiết</button>
      </div></div>
      ${groups}
      <div id="quoteBom"></div>`;
    $('#quotePdfBtn').onclick = () => downloadFile(`/api/quotes/${q.id}/pdf?userId=${currentUser}`);
    $('#quoteBomBtn').onclick = () => loadQuoteBom(q.id);
    $('#quoteCloseBtn').onclick = () => { $('#quoteDetail').innerHTML = ''; };
    $('#quoteDetail').scrollIntoView({ behavior: 'smooth' });
  } catch (e) {
    $('#quoteDetail').innerHTML = `<p class="warn">Không tải được chi tiết báo giá: ${esc(e.message)}</p>`;
  }
}

async function loadQuoteBom(id) {
  try {
    const d = await api(`/api/quotes/${id}/bom?userId=${currentUser}`);
    $('#quoteBom').innerHTML = `<div class="dash-card"><h3>Định mức vật tư (BOM)</h3>` +
      (d.lines.map(l => `<p class="meta">${esc(l.material)}: lượng tinh ${fmtQty(l.netQty)}, hao hụt ${l.wastePercent}%, định mức ${fmtQty(l.normQty)} ${esc(l.unit)}, ${fmtVnd(l.amount)}${l.sheetHint ? ', ' + esc(l.sheetHint) : ''}</p>`).join('') || '<p class="muted">Chưa có dòng BOM nào.</p>') +
      `<h3 style="margin-top:12px">Nhu cầu mua</h3>` +
      (d.needs.map(n => `<p class="meta">${esc(n.name)}: cần ${fmtQty(n.totalRequired)} ${esc(n.unit)}, kho còn ${fmtQty(n.stock)} ${esc(n.unit)}, ${n.enough ? 'Đủ' : 'THIẾU ' + fmtQty(n.shortfall) + ' ' + esc(n.unit)}</p>`).join('') || '<p class="muted">Chưa tính được nhu cầu mua.</p>') + `</div>`;
  } catch (e) {
    $('#quoteBom').innerHTML = `<p class="warn">Không tải được BOM: ${esc(e.message)}</p>`;
  }
}

async function showContracts() {
  if (!isManager()) { showToday(); return; }
  hideAllForV2();
  $('#contractsView').hidden = false;
  $('#tabContracts').classList.add('active');
  $('#contractDetail').innerHTML = '';
  loadContracts();
}

async function loadContracts() {
  $('#contractsList').innerHTML = '<p class="muted">Đang tải…</p>';
  try {
    const d = await api('/api/contracts?userId=' + currentUser);
    $('#contractsList').innerHTML = d.map(c =>
      `<div class="task-card" data-contract="${c.id}" style="cursor:pointer"><h3>${esc(c.code)}: ${esc(c.customer)}</h3>` +
      `<p class="sub">${esc(c.project)}</p><span class="chip">${esc(c.status)}</span>` +
      `<p class="meta">Giá trị: ${fmtVnd(c.totalValue)}, Ngày ký: ${esc(c.signDate || '—')}, Đã thu: ${fmtVnd(c.paidTotal)}, Còn lại: ${fmtVnd(c.remainingTotal)}, Đợt tới hạn: ${esc(c.nextDueDate || '—')}</p></div>`).join('')
      || '<p class="muted">Chưa có hợp đồng nào.</p>';
    document.querySelectorAll('#contractsList [data-contract]').forEach(el =>
      el.onclick = () => openContract(+el.dataset.contract));
  } catch (e) {
    $('#contractsList').innerHTML = `<p class="warn">Không tải được hợp đồng: ${esc(e.message)}</p>`;
  }
}

async function openContract(id) {
  try {
    const c = await api(`/api/contracts/${id}?userId=${currentUser}`);
    $('#contractDetail').innerHTML = `
      <div class="task-card"><h3>${esc(c.code)}: ${esc(c.customer)}</h3>
      <p class="sub">${esc(c.project)}, Báo giá gốc: ${esc(c.quoteCode || '')}, Giá trị: ${fmtVnd(c.totalValue)}</p>
      <span class="chip">${esc(c.status)}</span>
      <p class="meta">Ngày ký: ${esc(c.signDate || '—')}, Đã thu: ${fmtVnd(c.paidTotal)}, Còn lại: ${fmtVnd(c.remainingTotal)}</p>
      ${c.cancelReason ? `<p class="meta">Lý do hủy: ${esc(c.cancelReason)}</p>` : ''}
      <div class="actions">
        <button class="secondary" id="contractPdfBtn">Tải hợp đồng (PDF)</button>
        <button class="secondary" id="contractCloseBtn">Đóng chi tiết</button>
      </div></div>
      <div class="dash-card"><h3>Lịch thanh toán</h3>
      ${c.installments.map(i => `<p class="meta">Đợt ${i.order}: ${fmtVnd(i.amount)}, Hạn ${esc(i.dueDate)}, ${esc(i.status)}${i.paidAt ? ', ' + esc(i.paidAt) : ''}${i.paymentMethod ? ' (' + esc(i.paymentMethod) + ')' : ''}</p>`).join('') || '<p class="muted">Chưa có đợt thanh toán nào.</p>'}</div>
      <div class="dash-card"><h3>Đính kèm</h3>
      ${c.attachments.map(a => `<p class="meta"><a href="${esc(a.url)}" target="_blank">${esc(a.fileName)}</a> (${Math.round(a.fileSize / 1024)} KB), ${esc(a.uploadedAt)}, ${esc(a.uploadedBy)}</p>`).join('') || '<p class="muted">Chưa đính kèm file nào.</p>'}</div>`;
    $('#contractPdfBtn').onclick = () => downloadFile(`/api/contracts/${c.id}/pdf?userId=${currentUser}`);
    $('#contractCloseBtn').onclick = () => { $('#contractDetail').innerHTML = ''; };
    $('#contractDetail').scrollIntoView({ behavior: 'smooth' });
  } catch (e) {
    $('#contractDetail').innerHTML = `<p class="warn">Không tải được chi tiết hợp đồng: ${esc(e.message)}</p>`;
  }
}

async function showGantt() {
  hideAllForV2();
  $('#ganttView').hidden = false;
  $('#tabGantt').classList.add('active');
  if (!allProjects.length) {
    try { allProjects = await api('/api/projects'); } catch (e) { /* giữ danh sách cũ */ }
  }
  $('#gProject').innerHTML = allProjects.map(p => `<option value="${p.id}">${esc(p.name)}</option>`).join('');
  if (allProjects.length) {
    if (!ganttProjectId) ganttProjectId = String(allProjects[0].id);
    $('#gProject').value = ganttProjectId;
    loadGantt();
  } else {
    $('#ganttList').innerHTML = '<p class="muted">Chưa có dự án nào.</p>';
  }
}

async function loadGantt() {
  if (!ganttProjectId) return;
  $('#ganttList').innerHTML = '<p class="muted">Đang tải…</p>';
  try {
    const d = await api(`/api/gantt?projectId=${ganttProjectId}&userId=${currentUser}`);
    $('#ganttNote').textContent = d.hasBaseline
      ? 'Đã chốt baseline: thanh viền tím là kế hoạch, thanh cyan là thực tế.'
      : 'Chưa chốt baseline: chốt kế hoạch trên app desktop để so sánh.';
    $('#ganttList').innerHTML = d.rows.map(r => {
      // Sửa sau code-review (vòng việc 98, spec §3.8): màu chữ cờ BĐ5 dùng sắc tối
      // cùng hue, đạt ≥ 4,5:1 trên nền trắng — đỏ #B91C1C 6,47:1, cyan #0E7490 5,36:1
      // (màu tô cũ #EF4444 3,76:1 / #06B6D4 2,43:1 làm chữ đều dưới chuẩn).
      const flagStyle = r.flagId === 1 ? ' style="color:#B91C1C;font-weight:700"' : (r.flagId === 2 ? ' style="color:#0E7490"' : '');
      return `<div class="task-card"><h3>${esc(r.title)}</h3>
      <p class="sub">${esc(r.code)}, ${esc(r.stage)}, ${esc(r.assignee)}, Hạn ${esc(r.dueDate)}</p>
      <p class="meta">Kế hoạch: ${r.baselineStart ? esc(r.baselineStart) + ' → ' + esc(r.baselineEnd) : 'chưa chốt'}</p>
      <p class="meta">Kế hoạch ${r.plannedPercent}%</p>
      <div class="prog-track"><div class="prog-fill" style="width:${r.plannedPercent}%;background:#7C3AED"></div></div>
      <p class="meta">Thực tế ${r.actualPercent}%</p>
      <div class="prog-track"><div class="prog-fill" style="width:${r.actualPercent}%"></div></div>
      <p class="meta">Thực tế ${r.actualPercent}%, Kế hoạch ${r.plannedPercent}%, <span${flagStyle}>${esc(r.flag)}</span></p></div>`;
    }).join('') || '<p class="muted">Dự án chưa có việc nào.</p>';
  } catch (e) {
    $('#ganttList').innerHTML = `<p class="warn">Không tải được Gantt: ${esc(e.message)}</p>`;
  }
}

loadUsers().then(() => { loadFilterOptions().catch(() => {}); loadToday(); }).catch(e => { $('#taskList').innerHTML = `<p class="warn">Không tải được dữ liệu: ${esc(e.message)}</p>`; });
updateDetailTab();
