window.nbTheme = {
    accentVars: ['--nb-accent', '--nb-accent-rgb', '--nb-accent-text', '--nb-on-accent-fg'],
    setTheme: function (mode) {
        document.documentElement.setAttribute('data-theme', mode);
    },
    setAccent: function (vars) {
        const style = document.documentElement.style;
        for (const name of window.nbTheme.accentVars) style.removeProperty(name);
        if (!vars) return;
        for (const name in vars) style.setProperty(name, vars[name]);
    },
    apply: function (mode, vars) {
        window.nbTheme.setTheme(mode);
        window.nbTheme.setAccent(vars);
    },
    capturePointer: function (el, pointerId) {
        try { el.setPointerCapture(pointerId); } catch (e) { }
    }
};
