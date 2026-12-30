document.addEventListener("DOMContentLoaded", function () {
    // 1. Sidebar Drawer Controls
    const sidebar = document.getElementById("misSwipeSidebar");
    const backdrop = document.getElementById("misSidebarBackdrop");
    const openBtn = document.getElementById("openSidebarBtn");
    const closeBtn = document.getElementById("closeSidebarBtn");
    const edgeZone = document.getElementById("misEdgeSwipeZone");

    function openSidebar() {
        if (sidebar) sidebar.classList.add("open");
        if (backdrop) backdrop.classList.add("show");
    }

    function closeSidebar() {
        if (sidebar) sidebar.classList.remove("open");
        if (backdrop) backdrop.classList.remove("show");
    }

    if (openBtn) {
        openBtn.addEventListener("click", function (e) {
            e.preventDefault();
            openSidebar();
        });
    }

    if (closeBtn) closeBtn.addEventListener("click", closeSidebar);
    if (backdrop) backdrop.addEventListener("click", closeSidebar);

    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape") closeSidebar();
    });

    let edgeStartX = 0;
    if (edgeZone) {
        edgeZone.addEventListener("touchstart", function (e) {
            edgeStartX = e.touches[0].clientX;
        }, { passive: true });

        edgeZone.addEventListener("touchend", function (e) {
            if (e.changedTouches[0].clientX - edgeStartX > 50) {
                openSidebar();
            }
        }, { passive: true });
    }

    if (sidebar) {
        let sidebarStartX = 0;
        sidebar.addEventListener("touchstart", function (e) {
            sidebarStartX = e.touches[0].clientX;
        }, { passive: true });

        sidebar.addEventListener("touchend", function (e) {
            if (e.changedTouches[0].clientX - sidebarStartX < -60) {
                closeSidebar();
            }
        }, { passive: true });
    }

    document.querySelectorAll(".incident-row[data-ticket-url]").forEach(function (row) {
        row.addEventListener("click", function (event) {
            if (event.target instanceof Element && event.target.closest("a, button, input, select, form, .modal")) return;
            const ticketUrl = row.getAttribute("data-ticket-url");
            if (ticketUrl) window.location.href = ticketUrl;
        });
    });

    // 2. MIS Support Cards, Search Filter & Pagination
    const cards = document.querySelectorAll(".mc[data-filter]");
    const rows = Array.from(document.querySelectorAll("#incidents-pane .incident-row"));
    const tbody = document.getElementById("incidentsTableBody");
    const paginationBar =
        document.getElementById("supportPaginationFooter") ||
        document.getElementById("incidentPaginationBar");
    const searchInput = document.getElementById("tableSearchInput");
    const panelTitle = document.getElementById("panelTitle");
    const recordCount = document.getElementById("recordCount");
    const DONE = ["Resolved", "Closed"];
    const ROWS_PER_PAGE = 10;
    let currentFilter = "all";
    let currentPage = 1;
    let filteredRows = rows.slice();
    let noDataRow = document.getElementById("noDataRow");

    if (!noDataRow && tbody) {
        noDataRow = document.createElement("tr");
        noDataRow.id = "noDataRow";
        noDataRow.innerHTML = '<td colspan="8" class="text-center py-4 text-muted">No support tickets found.</td>';
        tbody.appendChild(noDataRow);
    }

    if (paginationBar) {
        paginationBar.classList.remove("custom-pagination-bar");
        paginationBar.classList.add("support-pagination-footer");
    }

    function renderPagination() {
        const totalItems = filteredRows.length;
        const totalPages = Math.max(1, Math.ceil(totalItems / ROWS_PER_PAGE));

        currentPage = Math.min(Math.max(currentPage, 1), totalPages);
        rows.forEach(function (row) { row.style.display = "none"; });

        const startIndex = (currentPage - 1) * ROWS_PER_PAGE;
        const visibleRows = filteredRows.slice(startIndex, startIndex + ROWS_PER_PAGE);

        visibleRows.forEach(function (row, index) {
            row.style.display = "";
            const numberCell = row.querySelector(".row-number");
            if (numberCell) numberCell.textContent = String(startIndex + index + 1);
        });

        if (noDataRow) noDataRow.style.display = totalItems === 0 ? "" : "none";
        if (recordCount) recordCount.textContent = totalItems + " records";
        if (!paginationBar) return;

        paginationBar.innerHTML = "";
        if (totalItems === 0) {
            paginationBar.style.display = "none";
            return;
        }

        paginationBar.style.display = "flex";

        const info = document.createElement("div");
        info.className = "support-pagination-info";
        info.textContent = `Showing page ${currentPage} of ${totalPages} (${startIndex + 1}–${startIndex + visibleRows.length} of ${totalItems})`;
        paginationBar.appendChild(info);

        const controls = document.createElement("div");
        controls.className = "support-pagination-controls";

        const prevBtn = document.createElement("button");
        prevBtn.type = "button";
        prevBtn.className = "support-page-btn";
        prevBtn.textContent = "‹ Previous";
        prevBtn.disabled = currentPage <= 1;
        prevBtn.addEventListener("click", function () {
            if (currentPage > 1) {
                currentPage--;
                renderPagination();
            }
        });
        controls.appendChild(prevBtn);

        for (let page = 1; page <= totalPages; page++) {
            const button = document.createElement("button");
            button.type = "button";
            button.className = "support-page-btn" + (page === currentPage ? " active" : "");
            button.textContent = String(page);
            button.addEventListener("click", function () {
                currentPage = page;
                renderPagination();
            });
            controls.appendChild(button);
        }

        const nextBtn = document.createElement("button");
        nextBtn.type = "button";
        nextBtn.className = "support-page-btn";
        nextBtn.textContent = "Next ›";
        nextBtn.disabled = currentPage >= totalPages;
        nextBtn.addEventListener("click", function () {
            if (currentPage < totalPages) {
                currentPage++;
                renderPagination();
            }
        });
        controls.appendChild(nextBtn);

        paginationBar.appendChild(controls);
    }

    function filterTable() {
        const query = searchInput ? searchInput.value.trim().toLowerCase() : "";

        filteredRows = rows.filter(function (row) {
            const status = row.getAttribute("data-status");
            const isUrgent = row.getAttribute("data-urgent") === "true";
            const text = row.innerText.toLowerCase();
            const filterMatch = currentFilter === "all" ||
                (currentFilter === "urgent" ? (isUrgent && DONE.indexOf(status) === -1) : status === currentFilter);
            const searchMatch = !query || text.indexOf(query) !== -1;
            return filterMatch && searchMatch;
        });

        currentPage = 1;
        renderPagination();
    }

    cards.forEach(function (card) {
        card.addEventListener("click", function () {
            cards.forEach(function (c) { c.classList.remove("active"); });
            card.classList.add("active");

            currentFilter = card.getAttribute("data-filter") || "all";
            if (panelTitle) {
                panelTitle.innerText = currentFilter === "all"
                    ? "MIS Support Tickets"
                    : currentFilter === "urgent"
                        ? "Urgent Cases"
                        : currentFilter + " Tickets";
            }

            filterTable();

            if (sidebar && sidebar.classList.contains("open")) {
                setTimeout(closeSidebar, 160);
            }
        });
    });

    if (searchInput) searchInput.addEventListener("input", filterTable);
    renderPagination();

    // 3. Sync Sidebar Mode & Form Builder Buttons Between Tabs
    const supportPanel = document.getElementById("sidebar-support-panel");
    const misPanel = document.getElementById("sidebar-mis-panel");
    const incidentsTab = document.getElementById("incidents-tab");
    const misTab = document.getElementById("mis-tab");
    const manageSupportBtn = document.getElementById("sidebarManageSupportFormBtn");
    const manageRequestBtn = document.getElementById("sidebarManageRequestFormBtn");

    function syncSidebarMode() {
        const isMisActive = misTab && misTab.classList.contains("active");
        if (supportPanel) supportPanel.style.display = isMisActive ? "none" : "block";
        if (misPanel) misPanel.style.display = isMisActive ? "block" : "none";
        if (manageSupportBtn) manageSupportBtn.style.display = isMisActive ? "none" : "flex";
        if (manageRequestBtn) manageRequestBtn.style.display = isMisActive ? "flex" : "none";
    }

    if (incidentsTab) incidentsTab.addEventListener("shown.bs.tab", syncSidebarMode);
    if (misTab) misTab.addEventListener("shown.bs.tab", syncSidebarMode);
    syncSidebarMode();

    // 4. MIS Request Filter Cards
    const misFilterBtns = document.querySelectorAll("[data-mis-filter]");
    misFilterBtns.forEach(function (btn) {
        btn.addEventListener("click", function () {
            const targetStatus = btn.getAttribute("data-mis-filter");
            misFilterBtns.forEach(function (b) { b.classList.toggle("active", b === btn); });

            const misRows = document.querySelectorAll("#mis-pane table tbody tr");
            misRows.forEach(function (row) {
                const badge = row.querySelector(".st-req");
                if (!badge) return;
                const rowStatus = badge.textContent.trim();
                const match =
                    targetStatus === "all" ||
                    rowStatus === targetStatus ||
                    (targetStatus === "Pending" && rowStatus === "New") ||
                    (targetStatus === "Approved" && rowStatus === "Approve");

                row.style.display = match ? "" : "none";
            });

            if (sidebar && sidebar.classList.contains("open")) {
                setTimeout(closeSidebar, 160);
            }
        });
    });

    // 5. Restore Active Tab from Query String (e.g., ?tab=mis-requests)
    const urlParams = new URLSearchParams(window.location.search);
    const requestedTab = urlParams.get("tab");

    if (requestedTab === "mis-requests") {
        const misTabTrigger =
            document.getElementById("mis-tab") ||
            document.querySelector('[data-bs-target="#mis-pane"], [href="#mis-pane"]');

        if (misTabTrigger && typeof bootstrap !== "undefined" && bootstrap.Tab) {
            const tabInstance = bootstrap.Tab.getOrCreateInstance(misTabTrigger);
            tabInstance.show();
        } else {
            if (incidentsTab) incidentsTab.classList.remove("active");
            if (misTab) misTab.classList.add("active");

            document.querySelectorAll(".tab-pane").forEach(function (pane) {
                pane.classList.remove("show", "active");
            });
            const misPane = document.getElementById("mis-pane");
            if (misPane) {
                misPane.classList.add("show", "active");
            }
            syncSidebarMode();
        }
    }

    // 6. Restore Active Chat Modal After Reload
    const activeModalId = sessionStorage.getItem("activeModal");
    if (activeModalId) {
        sessionStorage.removeItem("activeModal");
        const modalElement = document.getElementById(activeModalId);
        if (modalElement && typeof bootstrap !== "undefined" && bootstrap.Modal) {
            const modal = new bootstrap.Modal(modalElement);
            modal.show();
        }
    }

    // 7. Highlight Save Button When Status, AssignedTo, or Comments Change
    document.querySelectorAll(".action-update-form").forEach(function (form) {
        const initialStatus = form.dataset.initialStatus || "";
        const initialComments = form.dataset.initialComments || "";
        const initialAssigned = form.dataset.initialAssigned || "";

        const statusSelect = form.querySelector(".status-select");
        const noteInput = form.querySelector(".note-input");
        const assignedInput = form.querySelector(".assigned-input");
        const saveBtn = form.querySelector(".save-action-btn");

        function checkDirty() {
            if (!saveBtn) return;
            const currentStatus = statusSelect ? statusSelect.value : "";
            const currentComments = noteInput ? noteInput.value : "";
            const currentAssigned = assignedInput ? assignedInput.value : "";

            const isDirty =
                (currentStatus !== initialStatus) ||
                (currentComments !== initialComments) ||
                (currentAssigned !== initialAssigned);

            saveBtn.classList.toggle("is-dirty", isDirty);
        }

        if (statusSelect) statusSelect.addEventListener("change", checkDirty);
        if (noteInput) noteInput.addEventListener("input", checkDirty);
        if (assignedInput) assignedInput.addEventListener("input", checkDirty);
    });

    // 8. Format Submitted Timestamp (Realtime)
    function formatRelativeTime(dateObj) {
        const diffMs = Math.max(0, Date.now() - dateObj.getTime());
        const diffMins = Math.floor(diffMs / 60000);
        const diffHours = Math.floor(diffMins / 60);
        const diffDays = Math.floor(diffHours / 24);

        if (diffMins < 1) return "just now";
        if (diffMins < 60) return diffMins + "m ago";
        if (diffHours < 24) return diffHours + "h ago";
        return diffDays + "d ago";
    }

    function refreshTimestamps() {
        document.querySelectorAll(".timestamp-updated[data-timestamp]").forEach(function (el) {
            const dt = new Date(el.getAttribute("data-timestamp"));
            if (isNaN(dt.getTime())) return;
            const timeStr = dt.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
            el.innerHTML = `<i class="fa-regular fa-clock me-1"></i>Submitted ${timeStr} (${formatRelativeTime(dt)})`;
        });
    }

    refreshTimestamps();
    setInterval(refreshTimestamps, 60000);

    // 9. MIS Request Form Builder (By Section)
    const reqModalEl = document.getElementById("requestFormBuilderModal");
    const reqEditorEl = document.getElementById("rfbFieldEditorModal");
    if (reqModalEl && reqEditorEl && typeof bootstrap !== "undefined") {
        const reqEditorModal = bootstrap.Modal.getOrCreateInstance(reqEditorEl);
        const reqListEl = document.getElementById("reqFieldsList");
        const reqBadgeEl = document.getElementById("rfbFieldCountBadge");
        const reqActiveLabelEl = document.getElementById("reqActiveSectionLabel");
        const reqFormEl = document.getElementById("requestFieldForm");
        const reqTypeEl = document.getElementById("reqFieldType");
        const reqOptsWrapEl = document.getElementById("reqFieldOptionsWrap");
        const reqOpenAddBtn = document.getElementById("btnOpenAddReqField");

        let activeSection = "APPLICATION_INFO";
        let currentRequestFields = [];

        function getRequestToken() {
            return reqModalEl.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
        }

        function getRequestSectionTitle(code) {
            const btn = reqModalEl.querySelector(`#reqSectionTabs [data-section="${code}"] span`);
            return btn ? btn.textContent.trim() : code;
        }

        function escapeHtml(text) {
            const div = document.createElement("div");
            div.textContent = text || "";
            return div.innerHTML;
        }

        function renderRequestFields() {
            if (!reqListEl) return;

            if (!currentRequestFields.length) {
                reqListEl.innerHTML = '<div class="text-muted small text-center py-4">No custom fields in this section yet. Click <b>+ Add Field</b> to create one.</div>';
                return;
            }

            reqListEl.innerHTML = "";
            currentRequestFields.forEach(function (f, idx) {
                const card = document.createElement("div");
                card.className = "border rounded-3 p-3 bg-white d-flex justify-content-between align-items-center gap-2";
                card.innerHTML = `
                    <div class="d-flex align-items-center gap-2">
                        <div class="d-flex flex-column gap-1">
                            <button type="button" class="btn btn-sm btn-light border py-0 px-1" style="line-height:1;" data-req-move="-1" data-id="${f.id}" ${idx === 0 ? "disabled" : ""}>
                                <i class="fa-solid fa-chevron-up" style="font-size:10px;"></i>
                            </button>
                            <button type="button" class="btn btn-sm btn-light border py-0 px-1" style="line-height:1;" data-req-move="1" data-id="${f.id}" ${idx === currentRequestFields.length - 1 ? "disabled" : ""}>
                                <i class="fa-solid fa-chevron-down" style="font-size:10px;"></i>
                            </button>
                        </div>
                        <div>
                            <div class="fw-semibold text-dark">${escapeHtml(f.label)} ${f.isRequired ? '<span class="text-danger">*</span>' : ''}</div>
                            <div class="small text-muted">
                                <code>${escapeHtml(f.fieldKey)}</code> &middot; <span class="badge bg-light text-dark border">${escapeHtml(f.fieldType)}</span>
                            </div>
                        </div>
                    </div>
                    <div class="d-flex align-items-center gap-2">
                        <div class="form-check form-switch mb-0" title="Active on Portal">
                            <input class="form-check-input" type="checkbox" ${f.isActive ? "checked" : ""} data-req-toggle-id="${f.id}">
                        </div>
                        <button type="button" class="btn btn-sm btn-outline-secondary py-1 px-2" data-req-edit-id="${f.id}" title="Edit">
                            <i class="fa-solid fa-pen"></i>
                        </button>
                        <button type="button" class="btn btn-sm btn-outline-danger py-1 px-2" data-req-del-id="${f.id}" title="Disable">
                            <i class="fa-solid fa-trash-can"></i>
                        </button>
                    </div>`;
                reqListEl.appendChild(card);
            });
        }

        async function loadRequestSection(code) {
            activeSection = code;
            reqModalEl.querySelectorAll("#reqSectionTabs [data-section]").forEach(function (btn) {
                btn.classList.toggle("active", btn.getAttribute("data-section") === code);
            });
            if (reqActiveLabelEl) reqActiveLabelEl.textContent = getRequestSectionTitle(code);
            if (reqListEl) reqListEl.innerHTML = '<div class="text-muted small text-center py-4">Loading fields...</div>';

            const res = await fetch(`/AdminDashboard/GetRequestFormFields?sectionCode=${encodeURIComponent(code)}`);
            if (!res.ok) {
                if (reqListEl) reqListEl.innerHTML = '<div class="text-danger small text-center py-4">Failed to load fields.</div>';
                return;
            }

            const data = await res.json();
            currentRequestFields = data.fields || [];

            let totalActive = 0;
            reqModalEl.querySelectorAll("#reqSectionTabs [data-count]").forEach(function (badge) {
                const sec = badge.getAttribute("data-count");
                const count = (data.counts && data.counts[sec]) || 0;
                badge.textContent = count;
                totalActive += count;
            });
            if (reqBadgeEl) reqBadgeEl.textContent = `${totalActive} active`;

            renderRequestFields();
        }

        reqModalEl.querySelectorAll("#reqSectionTabs [data-section]").forEach(function (btn) {
            btn.addEventListener("click", function () {
                loadRequestSection(btn.getAttribute("data-section"));
            });
        });

        reqModalEl.addEventListener("shown.bs.modal", function () {
            loadRequestSection(activeSection);
        });

        if (reqTypeEl && reqOptsWrapEl) {
            reqTypeEl.addEventListener("change", function () {
                reqOptsWrapEl.classList.toggle("d-none", reqTypeEl.value !== "select");
            });
        }

        if (reqOpenAddBtn && reqFormEl) {
            reqOpenAddBtn.addEventListener("click", function () {
                reqFormEl.reset();
                document.getElementById("rfbEditorTitle").textContent = "Add Request Field";
                document.getElementById("reqFieldId").value = "0";
                document.getElementById("reqFieldSectionCode").value = activeSection;
                document.getElementById("reqFieldSectionDisplay").value = getRequestSectionTitle(activeSection);
                document.getElementById("reqFieldActive").checked = true;
                if (reqOptsWrapEl) reqOptsWrapEl.classList.add("d-none");
                reqEditorModal.show();
            });
        }

        if (reqListEl) {
            reqListEl.addEventListener("click", async function (e) {
                const editBtn = e.target.closest("[data-req-edit-id]");
                if (editBtn) {
                    const id = Number(editBtn.getAttribute("data-req-edit-id"));
                    const f = currentRequestFields.find(function (x) { return x.id === id; });
                    if (!f) return;

                    document.getElementById("rfbEditorTitle").textContent = "Edit Request Field";
                    document.getElementById("reqFieldId").value = f.id;
                    document.getElementById("reqFieldSectionCode").value = f.sectionCode;
                    document.getElementById("reqFieldSectionDisplay").value = getRequestSectionTitle(f.sectionCode);
                    document.getElementById("reqFieldLabel").value = f.label || "";
                    document.getElementById("reqFieldKey").value = f.fieldKey || "";
                    document.getElementById("reqFieldType").value = f.fieldType || "text";
                    document.getElementById("reqFieldPlaceholder").value = f.placeholder || "";
                    document.getElementById("reqFieldRequired").checked = !!f.isRequired;
                    document.getElementById("reqFieldActive").checked = !!f.isActive;

                    let opts = [];
                    try { opts = JSON.parse(f.optionsJson || "[]"); } catch { }
                    document.getElementById("reqFieldOptionsCsv").value = Array.isArray(opts) ? opts.join(", ") : "";
                    if (reqOptsWrapEl) reqOptsWrapEl.classList.toggle("d-none", f.fieldType !== "select");
                    reqEditorModal.show();
                    return;
                }

                const delBtn = e.target.closest("[data-req-del-id]");
                if (delBtn) {
                    const id = Number(delBtn.getAttribute("data-req-del-id"));
                    await fetch(`/AdminDashboard/DeleteRequestFormField?id=${id}`, {
                        method: "POST",
                        headers: { "RequestVerificationToken": getRequestToken() }
                    });
                    loadRequestSection(activeSection);
                    return;
                }

                const moveBtn = e.target.closest("[data-req-move]");
                if (moveBtn) {
                    const id = Number(moveBtn.getAttribute("data-id"));
                    const delta = Number(moveBtn.getAttribute("data-req-move"));
                    const idx = currentRequestFields.findIndex(function (x) { return x.id === id; });
                    const swapIdx = idx + delta;
                    if (idx < 0 || swapIdx < 0 || swapIdx >= currentRequestFields.length) return;

                    const payload = currentRequestFields.map(function (item, i) {
                        return {
                            id: item.id,
                            sortOrder: i === idx ? swapIdx + 1 : i === swapIdx ? idx + 1 : i + 1
                        };
                    });

                    await fetch("/AdminDashboard/ReorderRequestFormFields", {
                        method: "POST",
                        headers: {
                            "Content-Type": "application/json",
                            "RequestVerificationToken": getRequestToken()
                        },
                        body: JSON.stringify(payload)
                    });
                    loadRequestSection(activeSection);
                }
            });

            reqListEl.addEventListener("change", async function (e) {
                const toggle = e.target.closest("[data-req-toggle-id]");
                if (!toggle) return;
                const id = Number(toggle.getAttribute("data-req-toggle-id"));
                await fetch(`/AdminDashboard/ToggleRequestFormField?id=${id}`, {
                    method: "POST",
                    headers: { "RequestVerificationToken": getRequestToken() }
                });
                loadRequestSection(activeSection);
            });
        }

        if (reqFormEl) {
            reqFormEl.addEventListener("submit", async function (e) {
                e.preventDefault();
                const id = Number(document.getElementById("reqFieldId").value || 0);
                const url = id > 0
                    ? "/AdminDashboard/UpdateRequestFormField"
                    : "/AdminDashboard/AddRequestFormField";

                const body = new URLSearchParams(new FormData(reqFormEl));
                body.set("IsRequired", document.getElementById("reqFieldRequired").checked ? "true" : "false");
                body.set("IsActive", document.getElementById("reqFieldActive").checked ? "true" : "false");

                const res = await fetch(url, {
                    method: "POST",
                    headers: { "RequestVerificationToken": getRequestToken() },
                    body: body
                });

                if (res.ok) {
                    reqEditorModal.hide();
                    loadRequestSection(activeSection);
                } else {
                    alert("Could not save field. Please check your input and try again.");
                }
            });
        }
    }
});