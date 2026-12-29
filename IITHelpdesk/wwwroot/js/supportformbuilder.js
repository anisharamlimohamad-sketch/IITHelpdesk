let fbFields = [];

function getAntiForgeryToken() {
    const el = document.querySelector('input[name="__RequestVerificationToken"]');
    return el ? el.value : '';
}

function escapeHtml(str) {
    return String(str ?? '')
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}

function parseOptions(optionsJson) {
    if (!optionsJson) return [];
    try {
        const arr = JSON.parse(optionsJson);
        return Array.isArray(arr) ? arr : [];
    } catch {
        return [];
    }
}

async function loadSupportFormFields() {
    const listEl = document.getElementById('formFieldsList');
    if (listEl) listEl.innerHTML = '<div class="text-muted small text-center py-4">Loading fields...</div>';

    const res = await fetch('/AdminDashboard/GetSupportFormFields');
    if (!res.ok) {
        if (listEl) listEl.innerHTML = '<div class="text-danger small text-center py-4">Failed to load fields.</div>';
        return;
    }

    fbFields = await res.json();
    renderFbAll();
}

function renderFbAll() {
    renderFbList();
    renderFbPreview();
}

function renderFbList() {
    const listEl = document.getElementById('formFieldsList');
    const badge = document.getElementById('fbFieldCountBadge');
    const activeCount = fbFields.filter(f => f.isActive).length;
    if (badge) badge.textContent = `${activeCount} active / ${fbFields.length} total`;

    if (!listEl) return;
    if (fbFields.length === 0) {
        listEl.innerHTML = '<div class="text-muted small text-center py-4">No fields yet. Click <strong>Add Field</strong>.</div>';
        return;
    }

    listEl.innerHTML = fbFields.map((f, idx) => {
        const isFirst = idx === 0;
        const isLast = idx === fbFields.length - 1;
        const type = (f.fieldType || 'text').toLowerCase();
        const opts = parseOptions(f.optionsJson);

        return `
        <div class="border rounded-3 p-3 ${f.isActive ? 'bg-white' : 'bg-light opacity-75'}" style="border-style:${f.isActive ? 'solid' : 'dashed'} !important;">
            <div class="d-flex justify-content-between align-items-start gap-2">
                <div class="min-w-0">
                    <div class="d-flex align-items-center gap-1 flex-wrap">
                        <span class="fw-semibold text-dark small">${escapeHtml(f.label)}</span>
                        ${!f.isActive ? '<span class="badge bg-secondary-subtle text-secondary" style="font-size:10px;">Hidden</span>' : ''}
                    </div>
                    <div class="d-flex align-items-center gap-1 flex-wrap mt-1">
                        <span class="badge bg-primary-subtle text-primary text-uppercase" style="font-size:10px;">${escapeHtml(type)}</span>
                        <span class="badge ${f.isRequired ? 'bg-danger-subtle text-danger' : 'bg-light text-muted border'}" style="font-size:10px;">
                            ${f.isRequired ? 'Required' : 'Optional'}
                        </span>
                        ${type === 'select' ? `<small class="text-muted" style="font-size:10px;">${opts.length} opts</small>` : ''}
                    </div>
                </div>
                <div class="form-check form-switch mb-0">
                    <input class="form-check-input" type="checkbox" ${f.isActive ? 'checked' : ''} onchange="toggleFbField(${f.id})" title="Toggle Active/Hidden" />
                </div>
            </div>
            <div class="d-flex justify-content-between align-items-center mt-2 pt-2 border-top">
                <div class="btn-group btn-group-sm">
                    <button type="button" class="btn btn-outline-secondary py-0 px-2" ${isFirst ? 'disabled' : ''} onclick="moveFbField(${idx}, -1)" title="Move Up">
                        <i class="fa-solid fa-arrow-up"></i>
                    </button>
                    <button type="button" class="btn btn-outline-secondary py-0 px-2" ${isLast ? 'disabled' : ''} onclick="moveFbField(${idx}, 1)" title="Move Down">
                        <i class="fa-solid fa-arrow-down"></i>
                    </button>
                </div>
                <div class="d-flex gap-1">
                    <button type="button" class="btn btn-sm btn-link text-decoration-none py-0 px-2 fw-semibold" style="color:#9966cb;" onclick="openFbEditorModal(${f.id})">
                        <i class="fa-regular fa-pen-to-square me-1"></i>Edit
                    </button>
                    <button type="button" class="btn btn-sm btn-link text-danger text-decoration-none py-0 px-2 fw-semibold" onclick="deleteFbField(${f.id})">
                        <i class="fa-regular fa-trash-can me-1"></i>Delete
                    </button>
                </div>
            </div>
        </div>`;
    }).join('');
}

function renderFbPreview() {
    const container = document.getElementById('fbLivePreviewContainer');
    if (!container) return;

    const active = fbFields.filter(f => f.isActive);
    if (active.length === 0) {
        container.innerHTML = '<div class="col-12 text-center text-muted small py-4">No active fields to display.</div>';
        return;
    }

    container.innerHTML = active.map(f => {
        const type = (f.fieldType || 'text').toLowerCase();
        const isFull = type === 'textarea' || (f.fieldKey || '').toLowerCase() === 'category';
        const colClass = isFull ? 'col-12' : 'col-md-6';
        const req = f.isRequired ? '<span class="text-danger ms-1">*</span>' : '';
        const ph = escapeHtml(f.placeholder || '');

        let inputHtml = '';
        if (type === 'select') {
            const opts = parseOptions(f.optionsJson).map(o => `<option>${escapeHtml(o)}</option>`).join('');
            inputHtml = `<select class="form-select bg-light"><option selected disabled>${ph || 'Select an option'}</option>${opts}</select>`;
        } else if (type === 'textarea') {
            inputHtml = `<textarea class="form-control bg-light" rows="3" placeholder="${ph}"></textarea>`;
        } else {
            inputHtml = `<input type="${type === 'number' ? 'number' : 'text'}" class="form-control bg-light" placeholder="${ph}" />`;
        }

        return `
        <div class="${colClass}">
            <label class="form-label small fw-bold mb-1">${escapeHtml(f.label)}${req}</label>
            ${inputHtml}
        </div>`;
    }).join('');
}

function moveFbField(index, direction) {
    const target = index + direction;
    if (target < 0 || target >= fbFields.length) return;
    [fbFields[index], fbFields[target]] = [fbFields[target], fbFields[index]];
    renderFbAll();
}

async function saveFieldOrder() {
    const payload = fbFields.map((f, idx) => ({ id: f.id, sortOrder: idx + 1 }));
    const res = await fetch('/AdminDashboard/ReorderSupportFormFields', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': getAntiForgeryToken()
        },
        body: JSON.stringify(payload)
    });
    if (res.ok) await loadSupportFormFields();
}

async function toggleFbField(id) {
    const res = await fetch(`/AdminDashboard/ToggleSupportFormField?id=${id}`, {
        method: 'POST',
        headers: { 'RequestVerificationToken': getAntiForgeryToken() }
    });
    if (res.ok) {
        const data = await res.json();
        const item = fbFields.find(f => f.id === id);
        if (item) item.isActive = data.isActive;
        renderFbAll();
    }
}

async function deleteFbField(id) {
    if (!confirm('Hide/delete this field from the form?')) return;
    const res = await fetch(`/AdminDashboard/DeleteSupportFormField?id=${id}`, {
        method: 'POST',
        headers: { 'RequestVerificationToken': getAntiForgeryToken() }
    });
    if (res.ok) await loadSupportFormFields();
}

function toggleOptionsInput() {
    const type = document.getElementById('fieldType').value;
    document.getElementById('fieldOptionsWrap').classList.toggle('d-none', type !== 'select');
}

function openFbEditorModal(id) {
    const field = id ? fbFields.find(f => f.id === id) : null;
    document.getElementById('fbEditorTitle').textContent = field ? 'Edit Form Field' : 'Add New Form Field';
    document.getElementById('fieldId').value = field ? field.id : 0;
    document.getElementById('fieldLabel').value = field ? field.label : '';
    document.getElementById('fieldType').value = field ? (field.fieldType || 'text') : 'text';
    document.getElementById('fieldKey').value = field ? (field.fieldKey || '') : '';
    document.getElementById('fieldPlaceholder').value = field ? (field.placeholder || '') : '';
    document.getElementById('fieldOptionsCsv').value = field ? parseOptions(field.optionsJson).join(', ') : '';
    document.getElementById('fieldRequired').checked = field ? !!field.isRequired : false;
    document.getElementById('fieldActive').checked = field ? !!field.isActive : true;
    toggleOptionsInput();

    const modal = bootstrap.Modal.getOrCreateInstance(document.getElementById('fbFieldEditorModal'));
    modal.show();
}

document.addEventListener('DOMContentLoaded', () => {
    document.querySelector('[data-load-support-form-fields]')?.addEventListener('click', loadSupportFormFields);
    document.getElementById('fbSaveOrderBtn')?.addEventListener('click', saveFieldOrder);
    document.querySelector('[data-add-support-form-field]')?.addEventListener('click', () => openFbEditorModal(null));
    document.getElementById('fieldType')?.addEventListener('change', toggleOptionsInput);

    const form = document.getElementById('supportFieldForm');
    if (!form) return;

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        const id = parseInt(document.getElementById('fieldId').value || '0', 10);
        const url = id > 0 ? '/AdminDashboard/UpdateSupportFormField' : '/AdminDashboard/AddSupportFormField';

        const fd = new FormData(form);
        fd.set('IsRequired', document.getElementById('fieldRequired').checked ? 'true' : 'false');
        fd.set('IsActive', document.getElementById('fieldActive').checked ? 'true' : 'false');

        const res = await fetch(url, {
            method: 'POST',
            headers: { 'RequestVerificationToken': getAntiForgeryToken() },
            body: fd
        });

        if (res.ok) {
            bootstrap.Modal.getInstance(document.getElementById('fbFieldEditorModal'))?.hide();
            await loadSupportFormFields();
        }
    });
});