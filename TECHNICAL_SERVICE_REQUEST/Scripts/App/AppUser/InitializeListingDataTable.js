$(document).ready(function () {
    const selectedRoleTypes = new Set();

    $.fn.dataTable.ext.pager.numbers_length = 5;

    var $table = $("#user_table").DataTable({
        processing: true,
        serverSide: true,
        responsive: {
            details: {
                type: "column",
                target: "td.dtr-control"
            }
        },
        autoWidth: false,
        ajax: {
            url: requestUrl,
            type: 'GET',
            data: function (d) {
                d.userId = userId,
                    d.roleTypeFilter = [...selectedRoleTypes].join(",")
                console.log('Sending roleTypeFilter:', d.roleTypeFilter);
            },
            error: function (xhr, error, thrown) {
                Swal.fire({
                    title: "Error",
                    text: "An error occured. Please try again.",
                    icon: "error",
                    confirmButtonText: 'Understood',
                });
                console.error('Error loading data:', error);
            }
        },
        columns: [
            {
                data: null,
                name: "",
                orderable: false,
                className: "dtr-control all",
                render: function (data, type, row) {
                    return "";
                }
            },
            {
                data: null,
                name: "LastName",
                className: "all full-name",
                render: function (data, type, row) {
                    return row.LastName + ", " + row.FirstName + " " + (row.MiddleName ? row.MiddleName : "") + (row.ExtensionName ? row.ExtensionName : "");
                },
            },
            {
                data: 'Email',
                name: 'Email'
            },
            {
                data: 'ContactNumber',
                name: 'ContactNumber'
            },
            {
                data: null,
                name: 'RoleId',
                className: "all",
                render: function (data, type, row) {
                    const userPrivilegeName = row.Role?.trim().toUpperCase() ?? "UNKNOWN";

                    let htmlClass = "label-default";
                    if (userPrivilegeName === "ADMINISTRATOR" || userPrivilegeName === "ADMIN") {
                        htmlClass = 'label-success'
                    } else if (userPrivilegeName === "IT") {
                        htmlClass = 'label-warning'
                    }
                    return `<span class="label ${htmlClass}">${userPrivilegeName}</span>`;
                }
            },
            {
                data: null,
                orderable: false,
                render: function (data, type, row) {
                    return `<a class="btn btn-sm btn-primary" href="/User/Details/${row.Id}">
                                <i class="glyphicon glyphicon-eye-open"></i>
                            </a>`;
                }
            }
        ],
        columnDefs: [
            { responsivePriority: 1, targets: [1] },
            { responsivePriority: 2, targets: [4] },
            { responsivePriority: 3, targets: [2] },
            { responsivePriority: 4, targets: [3] }
        ],
        order: [[1, 'asc']], // Sort by last name asc
        pageLength: 10,
        lengthMenu: [[5, 10, 25, 50], [5, 10, 25, 50]],
        ordering: true,
        searching: true
    });

    $(".entries-container").on("click", ".filter-checkbox-entry", function (e) {
        const checkbox = $(this).children("input");
        if (checkbox.length !== 1) {
            return;
        }

        const val = checkbox.val();
        if (checkbox.is(":checked")) {
            selectedRoleTypes.add(val);    // add when checked
        } else {
            selectedRoleTypes.delete(val); // remove when unchecked
        }

        $table.ajax.reload();
    })

    // Clear role type filter
    $(".role-type-filter-group .clear-filter-button").on("click", function () {
        selectedRoleTypes.clear();
        $table.ajax.reload();

        // Uncheck boxes
        $(".role-type-filter-group .filter-checkbox-entry").each(function (idx, el) {
            $(el).children("input[type=\"checkbox\"]").prop("checked", false);
        })
    })

    // Setup SignalR connection
    var hub = $.connection.appUserHub;

    // Listen for new request notifications
    hub.client.refreshAppUserList = function () {
        $table.ajax.reload(null, false); // false keeps current page
    };

    // Start the SignalR connection
    $.connection.hub.start()
        .done(function () {
            console.log('SignalR connected');
        }).fail(function (error) {
            console.error('SignalR connection failed:', error);
        });
});