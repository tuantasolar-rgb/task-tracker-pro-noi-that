// Task Tracker Pro — Web thợ (V1): xem + cập nhật việc, KHÔNG tạo việc mới.
// Ảnh nén ngay trên máy (canvas → JPEG ≤ 1 MB) trước khi gửi — đúng quy tắc ảnh V1.
const MAX_PHOTO = 1024 * 1024;
const api = (p, opts) => fetch(p, opts).then(async r => {
  const j = await r.json().catch(() => ({}));
  if (!r.ok) throw new Error(j.error || ('Lỗi ' + r.status));
  return j;
});
const $ = s => document.querySelector(s);
let currentUser = null, currentTask = null, pendingPhotoKind = 2;

function esc(s) { return String(s ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c])); }

async function loadUsers() {
  const users = await api('/api/users');
  $('#userPicker').innerHTML = users.map(u => `<option value="${u.id}">${esc(u.name)} — ${esc(u.role)}</option>`).join('');
  currentUser = users[0]?.id;
  $('#userPicker').value = currentUser;
  $('#userPicker').onchange = e => { currentUser = +e.target.value; loadToday(); };
}

function taskCard(t) {
  const overdue = t.overdue ? `<p class="meta overdue">Quá hạn — hạn ${esc(t.dueDate)}</p>` : `<p class="meta">Hạn ${esc(t.dueDate)}</p>`;
  return `<article class="task-card" data-id="${t.id}">
    <h3>${esc(t.title)}</h3>
    ${t.isSample ? '<span class="chip sample">MẪU</span>' : ''}
    <p class="sub">${esc(t.code)} · ${esc(t.project)} — ${esc(t.location)}</p>
    <span class="chip ${['Moi','DangLam','ChoNghiemThu','HoanThanh','Huy'][t.statusId]}">${esc(t.status)}</span>
    <p class="meta">${esc(t.assignee)} · Checklist ${t.checklistPercent}%</p>${overdue}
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
  // F6: hiện đủ 4 nhóm — Quá hạn / Hôm nay / Sắp tới / Chờ nghiệm thu (kể cả hạn xa).
  $('#taskList').innerHTML =
    group('Quá hạn', d.overdue) + group('Hôm nay', d.today) +
    group('Sắp tới (1–3 ngày)', d.upcoming) + group('Chờ nghiệm thu', d.waiting)
    || '<p class="muted">Chưa có việc nào hôm nay.</p>';
}

function showDetail(t) {
  currentTask = t;
  $('#todayView').hidden = true; $('#detailView').hidden = false;
  $('#tabToday').classList.remove('active'); $('#tabDetail').classList.add('active');
  const photos = kind => t.photos.filter(p => p.kind === kind).map(p =>
    `<figure><img src="${esc(p.url)}" alt="Ảnh ${esc(p.kind)}"><figcaption>${esc(p.kind)} · ${esc(p.takenAt)} · ${esc(p.by)}${p.isSample ? ' · Ảnh mẫu — giữ chỗ' : ''}</figcaption></figure>`).join('');
  const warnSau = t.statusId === 1 && !t.photos.some(p => p.kind === 'Sau')
    ? '<p class="warn">Chưa có ảnh sau khi xong — chụp ít nhất 1 ảnh rồi gửi nghiệm thu.</p>' : '';
  const warnTruoc = t.statusId === 1 && t.stageId === 5 && !t.photos.some(p => p.kind === 'Trước')
    ? '<p class="warn">Việc ẩn (thi công thô) chưa có ảnh Trước khi lấp.</p>' : '';
  $('#detailBody').innerHTML = `
    <div class="task-card"><h3>${esc(t.title)}</h3>
      ${t.isSample ? '<span class="chip sample">MẪU</span>' : ''}
      <p class="sub">${esc(t.code)} · ${esc(t.project)} — ${esc(t.location)}</p>
      <span class="chip ${['Moi','DangLam','ChoNghiemThu','HoanThanh','Huy'][t.statusId]}">${esc(t.status)}</span>
      <p class="meta">${esc(t.assignee)} · Giao: ${esc(t.assigner)} · Hạn ${esc(t.dueDate)} · ${esc(t.stage)}</p>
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
      ${t.materials.map(m => `<p class="meta">${esc(m.name)} x${m.quantity} ${esc(m.unit)} — ${esc(m.status)}</p>`).join('') || '<p class="muted">Chưa có vật tư.</p>'}
      <label>Tên vật tư</label><input type="text" id="matName">
      <label>Số lượng</label><input type="number" id="matQty" value="1" min="1">
      <button class="secondary" id="reportShortage">Báo thiếu vật tư</button></div>
    ${t.statusId === 2 || t.statusId === 3 ? `<div class="task-card"><h3>Nghiệm thu</h3>
      ${t.approvals.map(a => `<p class="meta">${a.approved ? 'Duyệt' : 'Trả lại sửa'} — ${esc(a.by)} · ${esc(a.at)}${a.reason ? ' · ' + esc(a.reason) : ''}</p>`).join('') || '<p class="muted">Chưa có quyết định.</p>'}</div>` : ''}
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
    try { await api(`/api/tasks/${t.id}/material`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ name, quantity: +$('#matQty').value || 1, unit: '', shortage: true }) }); alert('Đã báo thiếu vật tư.'); openTask(t.id); }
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
    else if (act === 'open') { openTask(id); }
    else if (act === 'photo') { currentTask = await api(`/api/tasks/${id}`); pendingPhotoKind = 2; $('#photoInput').click(); }
  } catch (err) { alert(err.message); }
});

$('#backBtn').onclick = () => {
  $('#detailView').hidden = true; $('#todayView').hidden = false;
  $('#tabDetail').classList.remove('active'); $('#tabToday').classList.add('active');
  loadToday();
};
$('#tabToday').onclick = () => $('#backBtn').click();
$('#tabDetail').onclick = () => { if (currentTask) showDetail(currentTask); };

loadUsers().then(loadToday).catch(e => { $('#taskList').innerHTML = `<p class="warn">Không tải được dữ liệu — ${esc(e.message)}</p>`; });
