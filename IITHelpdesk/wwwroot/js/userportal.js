(function () {
    'use strict';

    const root = document.getElementById('mis-form');
    const misForm = document.getElementById('misMultiSectionForm');

    const deptFoldersMap = {
        Engineering: ['\\\\NAS\\ENG_Design', '\\\\NAS\\ENG_Drawing', '\\\\NAS\\ENG_Project'],
        Production: ['\\\\NAS\\PROD_Line', '\\\\NAS\\PROD_SOP', '\\\\NAS\\PROD_Output'],
        QA: ['\\\\NAS\\QA_Inspection', '\\\\NAS\\QA_Audit', '\\\\NAS\\QA_Report'],
        Purchasing: ['\\\\NAS\\PUR_Vendor', '\\\\NAS\\PUR_PR_PO', '\\\\NAS\\PUR_Quote'],
        Finance: ['\\\\NAS\\FIN_Ledger', '\\\\NAS\\FIN_Budget', '\\\\NAS\\FIN_Invoice'],
        HR: ['\\\\NAS\\HR_Staff', '\\\\NAS\\HR_Training', '\\\\NAS\\HR_Policy'],
        Maintenance: ['\\\\NAS\\MNT_PM', '\\\\NAS\\MNT_Sparepart', '\\\\NAS\\MNT_Facility']
    };

    function showForm(formId) {
        const dashboard = document.getElementById('selection-dashboard');
        const landingExtra = document.getElementById('landing-extra');

        if (dashboard) dashboard.style.display = 'none';
        if (landingExtra) landingExtra.style.display = 'none';

        document.querySelectorAll('.form-container').forEach(function (container) {
            container.classList.remove('active-form');
            container.classList.add('hide');
        });

        const targetForm = document.getElementById(formId);
        if (targetForm) {
            targetForm.classList.remove('hide');
            targetForm.classList.add('active-form');
        }

        window.scrollTo({ top: 120, behavior: 'smooth' });
    }

    function goBackToDashboard() {
        const dashboard = document.getElementById('selection-dashboard');
        const landingExtra = document.getElementById('landing-extra');

        document.querySelectorAll('.form-container').forEach(function (container) {
            container.classList.remove('active-form');
            container.classList.add('hide');
        });

        if (dashboard) dashboard.style.display = 'flex';
        if (landingExtra) landingExtra.style.display = 'block';

        window.scrollTo({ top: 0, behavior: 'smooth' });
    }

    document.addEventListener('click', function (event) {
        const showButton = event.target.closest('[data-show-form]');
        if (showButton) {
            showForm(showButton.dataset.showForm);
            return;
        }

        if (event.target.closest('[data-back-dashboard]')) {
            goBackToDashboard();
        }
    });

    if (!root) return;

    function findAll(selector) {
        return Array.from(root.querySelectorAll(selector));
    }

    function getCheckedValues(name) {
        return findAll('[name="' + name + '"]:checked').map(function (input) {
            return input.value;
        });
    }

    function loadDeptNasFolders() {
        const departmentSelect = root.querySelector('#Department');
        const container = root.querySelector('#deptNasFolderOptions');
        if (!departmentSelect || !container) return;

        const department = departmentSelect.value;
        const folders = deptFoldersMap[department] || [];

        if (!department) {
            container.innerHTML = '<span class="hint">Select a department first to view available NAS shared folders.</span>';
            return;
        }

        if (!folders.length) {
            container.innerHTML = '<span class="hint">No preset NAS folders for ' + department + '. Enter folder paths below.</span>';
            return;
        }

        container.innerHTML = folders.map(function (folder, index) {
            return '<label class="opt">' +
                '<input type="checkbox" class="nas-preset-cb" id="nasPreset_' + index + '" value="' + folder + '">' +
                '<span>' + folder + '</span>' +
                '</label>';
        }).join('');
    }

    function buildApprovalChain(activeSections) {
        const steps = ['Department approval'];
        const selectedSystems = getCheckedValues('ONLINE_Systems');

        if (activeSections.includes('ONLINE') && selectedSystems.includes('HRME')) {
            steps.push('HR approval before MIS');
        }

        if (activeSections.includes('ONLINE') &&
            (selectedSystems.includes('SAPB1') || selectedSystems.includes('ePR'))) {
            steps.push('MIS takeover');
            steps.push('Purchasing PIC approval');
            steps.push('MIS completion');
        } else if (activeSections.includes('ASSET_RETURN_R03')) {
            steps.push('Superior verification');
            steps.push('MIS asset return and account deactivation');
        } else {
            steps.push('MIS fulfillment');
        }

        if (activeSections.includes('MOBILE')) {
            steps.push('VP / President authorization');
        }

        return steps.map(function (step, index) {
            return (index + 1) + '. ' + step;
        }).join(' \u2192 ');
    }

    function syncSectionsAndApproval() {
        const company = getCheckedValues('Company')[0];
        const mobileToggle = root.querySelector('.section-toggle[value="MOBILE"]');

        if (mobileToggle) {
            mobileToggle.disabled = company !== 'NGKGT';
            if (company !== 'NGKGT') mobileToggle.checked = false;
        }

        const sectionToggles = findAll('.section-toggle');
        const activeSections = sectionToggles
            .filter(function (toggle) { return toggle.checked; })
            .map(function (toggle) { return toggle.value; });

        findAll('.req-section').forEach(function (section) {
            section.classList.toggle('hide', !activeSections.includes(section.dataset.code));
        });

        findAll('[data-when]').forEach(function (element) {
            const visible = element.dataset.when.split('&').every(function (condition) {
                const equalsIndex = condition.indexOf('=');
                if (equalsIndex < 0) return false;

                const fieldName = condition.slice(0, equalsIndex);
                const allowedValues = condition.slice(equalsIndex + 1).split('|');
                const selectedValues = getCheckedValues(fieldName);

                return allowedValues.some(function (value) {
                    return selectedValues.includes(value);
                });
            });

            element.classList.toggle('hide', !visible);
        });

        findAll('[data-req]').forEach(function (element) {
            element.required = !element.closest('.hide');
        });

        findAll('.opts[data-reqgroup]').forEach(function (group) {
            const firstInput = group.querySelector('input');
            if (!firstInput) return;

            const invalid = !group.closest('.hide') && !group.querySelector(':checked');
            firstInput.setCustomValidity(invalid ? 'Tick at least one option.' : '');
        });

        const sectionError = activeSections.length === 0
            ? 'Select at least one request section.'
            : '';
        if (sectionToggles.length) {
            sectionToggles[0].setCustomValidity(sectionError);
        }

        const countElement = root.querySelector('#misCount');
        const approvalBox = root.querySelector('#combinedApprovalBox');
        const approvalSteps = root.querySelector('#combinedApprovalSteps');

        if (countElement) countElement.textContent = activeSections.length + ' selected';
        if (approvalBox) approvalBox.classList.toggle('hide', activeSections.length === 0);
        if (approvalSteps) approvalSteps.textContent = buildApprovalChain(activeSections);

        return activeSections;
    }

    function serializeMisDetails() {
        const details = {};

        findAll('.sec-input').forEach(function (input) {
            if (input.closest('.hide') || input.disabled) return;
            if ((input.type === 'radio' || input.type === 'checkbox') && !input.checked) return;

            const section = input.dataset.section;
            const field = input.dataset.field;
            if (!section || !field) return;

            details[section] = details[section] || {};

            if (input.type === 'checkbox') {
                details[section][field] = details[section][field] || [];
                details[section][field].push(input.value);
            } else {
                details[section][field] = input.value;
            }
        });

        const nasPresets = findAll('.nas-preset-cb:checked').map(function (input) {
            return input.value;
        });

        if (nasPresets.length) {
            details.ONLINE = details.ONLINE || {};
            details.ONLINE.DeptNasFolders = nasPresets;
        }

        return details;
    }

    if (misForm) {
        misForm.addEventListener('submit', function () {
            const activeSections = syncSectionsAndApproval();
            const details = serializeMisDetails();

            const sectionsInput = root.querySelector('#SelectedSectionsJson');
            const detailsInput = root.querySelector('#DynamicDetailsJson');

            if (sectionsInput) sectionsInput.value = JSON.stringify(activeSections);
            if (detailsInput) detailsInput.value = JSON.stringify(details);
        });
    }

    const departmentSelect = root.querySelector('#Department');
    if (departmentSelect) {
        departmentSelect.addEventListener('change', loadDeptNasFolders);
    }

    root.addEventListener('change', syncSectionsAndApproval);
    loadDeptNasFolders();
    syncSectionsAndApproval();
})();
