(function () {
    'use strict';

    let currentFormFields = [];

    function getAntiForgeryToken() {
        const tokenInput = document.querySelector('#supportFieldForm input[name="__RequestVerificationToken"]');
        return tokenInput ? tokenInput.value : '';
    }

    function showBuilderError(message) {
        const list = document.getElementById('formFieldsList');
        if (!list) return;

        let alert = document.getElementById('formBuilderError');
        if (!alert) {
            alert = document.createElement('div');
            alert.id = 'formBuilderError';
            alert.className = 'alert alert-danger py-2 mb-2';
            list.prepend(alert);
        }

        alert.textContent = message;
    }

    function clearBuilderError() {
        const alert = document.getElementById('formBuilderError');
        if (alert) alert.remove();
    }

    async function readErrorMessage(response) {
        try {
            const body = await response.json();
            if (body && body.message) return body.message;
        } catch (error) {
            if (!(error instanceof SyntaxError)) throw error;
        }

        return response.statusText || 'The request could not be completed.';
    }

    async function ensureSuccess(response) {
        if (!response.ok) {
            throw new Error(await readErrorMessage(response));
        }

        return response;
    }

    function toggleOptionsInput() {
        const type = document.getElementById('fieldType');
        const optionsWrap = document.getElementById('fieldOptionsWrap');
        if (type && optionsWrap) {
            optionsWrap.classList.toggle('d-none', type.value !== 'select');
        }
    }

    function resetFieldEditor() {
        const form = document.getElementById('supportFieldForm');
        if (!form) return;

        form.reset();
        document.getElementById('fieldId').value = '0';
        document.getElementById('fieldKey').disabled = false;
        document.getElementById('fieldEditorTitle').textContent = 'Add New Question';
        toggleOptionsInput();
    }

    async function loadSupportFormFields() {
        const list = document.getElementById('formFieldsList');
        if (!list) return;

        clearBuilderError();
        list.innerHTML = '<div class="text-muted small py-3">Loading fields...</div>';

        try {
            const response = await ensureSuccess(await fetch('/AdminDashboard/GetSupportFormFields'));
            currentFormFields = await response.json();
            renderFormFieldsList();
        } catch (error) {
            list.innerHTML = '<div class="text-muted small py-3">Unable to load fields.</div>';
            showBuilderError('Could not load support form fields: ' + error.message);
        }
    }

    function renderFormFieldsList() {
        const wrap = document.getElementById('formFieldsList');
        if (!wrap) return;

        clearBuilderError();
        if (!currentFormFields.length) {
            wrap.innerHTML = '<div class="text-muted small py-3">No fields configured yet.</div>';
            return;
        }

        wrap.innerHTML = currentFormFields.map(function (field, index) {
            let optionsText = '';
            if (field.optionsJson) {
                try {
                    const parsed = JSON.parse(field.optionsJson);
                    if (Array.isArray(parsed) && parsed.length) {
                        optionsText = ' - [' + parsed.join(', ') + ']';
                    }
                } catch (error) {
                    optionsText = ' - [Invalid options JSON]';
                }
            }

            return `
                <div class="p-3 rounded-3 border bg-white d-flex justify-content-between align-items-center gap-3 ${field.isActive ? '' : 'opacity-50'}">
                    <div>
                        <div class="fw-semibold text-dark">
                            ${escapeHtml(field.label)}
                            <span class="badge bg-secondary-subtle text-dark ms-1">${escapeHtml(field.fieldType)}</span>
                            ${field.isRequired ? '<span class="badge bg-danger-subtle text-danger ms-1">Required</span>' : ''}
                            ${!field.isActive ? '<span class="badge bg-warning-subtle text-dark ms-1">Hidden</span>' : ''}
                        </div>
                        <div class="small text-muted">key: <code>${escapeHtml(field.fieldKey)}${escapeHtml(optionsText)}</code></div>
                    </div>
                    <div class="d-flex align-items-center gap-1 flex-nowrap">
                        <button type="button" class="btn btn-sm btn-light border" onclick="moveField(${index}, -1)" ${index === 0 ? 'disabled' : ''} title="Move Up">
                            <i class="fa-solid fa-arrow-up"></i>
                        </button>
                        <button type="button" class="btn btn-sm btn-light border" onclick="moveField(${index}, 1)" ${index === currentFormFields.length - 1 ? 'disabled' : ''} title="Move Down">
                            <i class="fa-solid fa-arrow-down"></i>
                        </button>
                        <button type="button" class="btn btn-sm btn-outline-primary" onclick="editField(${field.id})" title="Edit">
                            <i class="fa-solid fa-pen"></i>
                        </button>
                        <button type="button" class="btn btn-sm ${field.isActive ? 'btn-outline-warning' : 'btn-outline-success'}" onclick="toggleField(${field.id})" title="${field.isActive ? 'Hide' : 'Enable'}">
                            <i class="fa-solid ${field.isActive ? 'fa-eye-slash' : 'fa-eye'}"></i>
                        </button>
                        <button type="button" class="btn btn-sm btn-outline-danger" onclick="deleteField(${field.id})" title="Delete">
                            <i class="fa-solid fa-trash"></i>
                        </button>
                    </div>
                </div>
            `;
        }).join('');
    }

    function editField(id) {
        const field = currentFormFields.find(function (item) { return item.id === id; });
        if (!field) return;

        document.getElementById('fieldId').value = field.id;
        document.getElementById('fieldLabel').value = field.label;
        document.getElementById('fieldKey').value = field.fieldKey;
        document.getElementById('fieldKey').disabled = true;
        document.getElementById('fieldType').value = field.fieldType;
        document.getElementById('fieldPlaceholder').value = field.placeholder || '';
        document.getElementById('fieldRequired').checked = !!field.isRequired;
        document.getElementById('fieldActive').checked = !!field.isActive;
        document.getElementById('fieldEditorTitle').textContent = 'Edit Question';

        let csv = '';
        if (field.optionsJson) {
            try {
                const parsed = JSON.parse(field.optionsJson);
                if (Array.isArray(parsed)) csv = parsed.join(', ');
            } catch (error) {
                showBuilderError('The selected field has invalid options JSON and may need to be updated.');
            }
        }
        document.getElementById('fieldOptionsCsv').value = csv;
        toggleOptionsInput();
    }

    function moveField(index, delta) {
        const target = index + delta;
        if (target < 0 || target >= currentFormFields.length) return;

        const temp = currentFormFields[index];
        currentFormFields[index] = currentFormFields[target];
        currentFormFields[target] = temp;
        currentFormFields.forEach(function (field, order) { field.sortOrder = order + 1; });
        renderFormFieldsList();
    }

    async function saveFieldOrder() {
        const payload = currentFormFields.map(function (field, index) {
            return { id: field.id, sortOrder: index + 1 };
        });

        try {
            const response = await fetch('/AdminDashboard/ReorderSupportFormFields', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': getAntiForgeryToken()
                },
                body: JSON.stringify(payload)
            });
            await ensureSuccess(response);
            await loadSupportFormFields();
        } catch (error) {
            showBuilderError('Could not save field order: ' + error.message);
        }
    }

    async function toggleField(id) {
        const formData = new FormData();
        formData.append('id', id);
        formData.append('__RequestVerificationToken', getAntiForgeryToken());

        try {
            await ensureSuccess(await fetch('/AdminDashboard/ToggleSupportFormField', { method: 'POST', body: formData }));
            await loadSupportFormFields();
        } catch (error) {
            showBuilderError('Could not update the field: ' + error.message);
        }
    }

    async function deleteField(id) {
        if (!window.confirm('Remove this question from the support form?')) return;

        const formData = new FormData();
        formData.append('id', id);
        formData.append('hardDelete', 'false');
        formData.append('__RequestVerificationToken', getAntiForgeryToken());

        try {
            await ensureSuccess(await fetch('/AdminDashboard/DeleteSupportFormField', { method: 'POST', body: formData }));
            await loadSupportFormFields();
        } catch (error) {
            showBuilderError('Could not remove the field: ' + error.message);
        }
    }

    function escapeHtml(value) {
        return String(value ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    window.toggleOptionsInput = toggleOptionsInput;
    window.resetFieldEditor = resetFieldEditor;
    window.loadSupportFormFields = loadSupportFormFields;
    window.editField = editField;
    window.moveField = moveField;
    window.saveFieldOrder = saveFieldOrder;
    window.toggleField = toggleField;
    window.deleteField = deleteField;

    const fieldForm = document.getElementById('supportFieldForm');
    if (fieldForm) {
        fieldForm.addEventListener('submit', async function (event) {
            event.preventDefault();
            clearBuilderError();

            const id = Number(document.getElementById('fieldId').value || 0);
            const url = id > 0
                ? '/AdminDashboard/UpdateSupportFormField'
                : '/AdminDashboard/AddSupportFormField';
            const formData = new FormData(fieldForm);
            formData.set('IsRequired', document.getElementById('fieldRequired').checked ? 'true' : 'false');
            formData.set('IsActive', document.getElementById('fieldActive').checked ? 'true' : 'false');

            try {
                await ensureSuccess(await fetch(url, { method: 'POST', body: formData }));
                resetFieldEditor();
                await loadSupportFormFields();
            } catch (error) {
                showBuilderError('Could not save the field: ' + error.message);
            }
        });
    }
})();
