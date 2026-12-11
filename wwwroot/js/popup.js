window.nbPopup = {
    contentHeight: async function (selector) {
        if (document.fonts && document.fonts.ready) await document.fonts.ready;
        const el = document.querySelector(selector);
        if (!el) return 0;
        const last = el.lastElementChild || el;
        const cs = getComputedStyle(el);
        const bottom = last.getBoundingClientRect().bottom
            + parseFloat(cs.paddingBottom || '0')
            + parseFloat(cs.borderBottomWidth || '0');
        return Math.ceil(bottom * (window.devicePixelRatio || 1));
    }
};
