// Sign-in and password pages
// The picture and the form fill the rest of the screen below the header (see .auth-page in public-fe101.css):
// the header's height depends on the window width, so measure where the section starts
(function () {
    const page = document.querySelector('.auth-page');
    if (!page) return;
    const fit = () => page.style.setProperty('--auth-top', page.getBoundingClientRect().top + window.scrollY + 'px');
    fit();
    window.addEventListener('resize', fit);
})();
