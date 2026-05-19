window.nexusbank = { scrollTop: () => window.scrollTo({ top: 0 }) };

document.addEventListener('input', function(e) {
    if (!e.target.matches('.js-card-input')) return;
    var v = e.target.value.replace(/\D/g, '').slice(0, 16);
    var fmt = v.match(/.{1,4}/g)?.join(' ') ?? '';
    if (e.target.value !== fmt) {
        var pos = e.target.selectionStart;
        e.target.value = fmt;
        // Adjust cursor for added spaces
        e.target.setSelectionRange(pos + (fmt.length - v.length > 0 ? 1 : 0), pos + (fmt.length - v.length > 0 ? 1 : 0));
    }
});
