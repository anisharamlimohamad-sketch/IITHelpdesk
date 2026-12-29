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
    const paginationBar = document.getElementById("incidentPaginationBar");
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

    function renderPagination() {
        const totalItems = filteredRows.length;
        const totalPages = Math.ceil(totalItems / ROWS_PER_PAGE);

        currentPage = Math.min(Math.max(currentPage, 1), totalPages || 1);
        rows.forEach(function (row) { row.style.display = "none"; });

        const startIndex = (currentPage - 1) * ROWS_PER_PAGE;
        filteredRows.slice(startIndex, startIndex + ROWS_PER_PAGE).forEach(function (row, index) {
            row.style.display = "";
            const numberCell = row.querySelector(".row-number");
            if (numberCell) numberCell.textContent = String(startIndex + index + 1);
        });

        if (noDataRow) noDataRow.style.display = totalItems === 0 ? "" : "none";
        if (recordCount) recordCount.textContent = totalItems + " records";
        if (!paginationBar) return;

        paginationBar.innerHTML = "";
        paginationBar.style.display = totalItems === 0 ? "none" : "flex";

        for (let page = 1; page <= totalPages; page++) {
            const button = document.createElement("button");
            button.type = "button";
            button.className = "page-btn" + (page === currentPage ? " active" : "");
            button.textContent = String(page);
            button.setAttribute("aria-label", "Go to page " + page);
            if (page === currentPage) button.setAttribute("aria-current", "page");
            button.addEventListener("click", function () {
                currentPage = page;
                renderPagination();
            });
            paginationBar.appendChild(button);
        }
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

    // 3. Sync Sidebar Mode Between Tabs
    const supportPanel = document.getElementById("sidebar-support-panel");
    const misPanel = document.getElementById("sidebar-mis-panel");
    const incidentsTab = document.getElementById("incidents-tab");
    const misTab = document.getElementById("mis-tab");

    function syncSidebarMode() {
        const isMisActive = misTab && misTab.classList.contains("active");
        if (supportPanel) supportPanel.style.display = isMisActive ? "none" : "block";
        if (misPanel) misPanel.style.display = isMisActive ? "block" : "none";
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
});

const paginationBar = document.getElementById("supportPaginationFooter");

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
    info.textContent = `Showing ${startIndex + 1}–${startIndex + visibleRows.length} of ${totalItems} records`;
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