// Reset password: live check of the rules, show / hide the password
(function () {
    const form = document.getElementById('reset-form');
    if (!form) return;
    const pwd = document.getElementById('NewPassword');
    const confirm = document.getElementById('ConfirmPassword');
    const match = form.querySelector('.auth-match');
    const rules = {
        length: v => v.length >= 8,
        letter: v => /\p{L}/u.test(v),
        digit: v => /\d/.test(v),
    };

    function tick() {
        const v = pwd.value;
        form.querySelectorAll('.auth-rules li').forEach(li => {
            const ok = rules[li.dataset.rule](v);
            li.classList.toggle('text-success', ok);
            li.classList.toggle('text-muted', !ok);
            li.querySelector('i').className = (ok ? 'bi bi-check-circle-fill' : 'bi bi-circle') + ' me-1';
        });
        if (!confirm.value) {
            match.textContent = '';
        } else if (confirm.value === v) {
            match.className = 'small mb-4 auth-match text-success';
            match.innerHTML = '<i class="bi bi-check-circle-fill me-1" aria-hidden="true"></i>The passwords match';
        } else {
            match.className = 'small mb-4 auth-match text-danger';
            match.innerHTML = '<i class="bi bi-x-circle me-1" aria-hidden="true"></i>The passwords do not match yet';
        }
    }
    pwd.addEventListener('input', tick);
    confirm.addEventListener('input', tick);
    tick();

    // Show / hide the typed password
    form.querySelectorAll('.auth-reveal').forEach(btn => btn.addEventListener('click', () => {
        const input = document.getElementById(btn.dataset.reveal);
        const show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        btn.setAttribute('aria-pressed', String(show));
        btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
        btn.querySelector('i').className = show ? 'bi bi-eye-slash' : 'bi bi-eye';
    }));
})();
