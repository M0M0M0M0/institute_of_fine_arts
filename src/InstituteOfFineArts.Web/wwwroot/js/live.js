// Live updates (Infrastructure/Live on the server). The server sends "changed" with the topics that changed
// ("competitions", "competition:12", "submission:345", "clock"…), never the data itself:
// - the page follows the topics written by the layout in <body data-live="…"> (chosen by LivePageFilter) and loads
//   itself again when one of them changes; "clock" (a new day began) concerns every live page except the
//   notification list;
// - a page where something was typed, or with a dialog open, is not reloaded: a bar offers to reload it instead;
// - "notifications" refreshes the bell of the top bar.
(function () {
    'use strict';
    if (!window.signalR) return;

    const watched = (document.body.dataset.live || '').split(/\s+/).filter(Boolean);
    const bell = () => document.getElementById('notification-bell');
    if (watched.length === 0 && !bell()) return;

    // Something typed in a form of this page: a reload would lose it
    let typed = false;
    const markTyped = e => { if (e.target.closest && e.target.closest('form')) typed = true; };
    document.addEventListener('input', markTyped, true);
    document.addEventListener('change', markTyped, true);

    function concernsPage(topics) {
        return topics.some(t => t === 'clock'
            ? watched.some(w => w !== 'notifications')
            : watched.includes(t));
    }

    let reloadTimer = null;
    let reloadWhenVisible = false;

    function pageChanged() {
        // Several saves in a row (e.g. publishing results) give one reload
        clearTimeout(reloadTimer);
        reloadTimer = setTimeout(() => {
            if (typed || document.querySelector('.modal.show, .swal2-container')) {
                showBar();
            } else if (document.hidden) {
                reloadWhenVisible = true;
            } else {
                window.location.reload();
            }
        }, 700);
    }

    document.addEventListener('visibilitychange', () => {
        if (!document.hidden && reloadWhenVisible) {
            reloadWhenVisible = false;
            pageChanged();
        }
    });

    function showBar() {
        if (document.getElementById('live-bar')) return;
        const bar = document.createElement('div');
        bar.id = 'live-bar';
        bar.setAttribute('role', 'status');
        bar.className = 'alert alert-info shadow d-flex align-items-center gap-3 mb-0 position-fixed bottom-0 start-50 translate-middle-x';
        bar.style.zIndex = 2000;
        bar.style.marginBottom = '1rem';
        bar.innerHTML = '<span><i class="bi bi-arrow-repeat me-1" aria-hidden="true"></i>This page has changed.</span>'
            + '<button type="button" class="btn btn-sm btn-primary">Reload</button>'
            + '<button type="button" class="btn-close" aria-label="Close"></button>';
        bar.querySelector('.btn-primary').addEventListener('click', () => window.location.reload());
        bar.querySelector('.btn-close').addEventListener('click', () => bar.remove());
        document.body.appendChild(bar);
    }

    async function refreshBell() {
        const current = bell();
        // Not while its list is open in front of the user
        if (!current || current.querySelector('.dropdown-menu.show')) return;
        try {
            const response = await fetch('/notifications/bell', { credentials: 'same-origin' });
            if (!response.ok) return;
            const html = (await response.text()).trim();
            if (html.startsWith('<li')) current.outerHTML = html;
        } catch {
            // Offline for a moment: the next signal or page load shows it
        }
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/live')
        .withAutomaticReconnect()
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    connection.on('changed', topics => {
        if (topics.includes('notifications')) {
            refreshBell();
            if (watched.includes('notifications')) pageChanged();
        }
        if (concernsPage(topics)) pageChanged();
    });

    // Back after a lost connection: a notification may have come meanwhile
    connection.onreconnected(() => refreshBell());
    // Reconnecting gave up (server down for a while): keep trying in the background
    connection.onclose(() => start(5000));

    async function start(delay) {
        try {
            await connection.start();
        } catch {
            // Server not reachable yet: try again, waiting a little longer each time (at most a minute)
            setTimeout(() => start(Math.min(delay * 2, 60000)), delay);
        }
    }
    start(5000);
})();
