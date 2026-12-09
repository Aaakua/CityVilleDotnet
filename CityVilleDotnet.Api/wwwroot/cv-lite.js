(function () {
    "use strict";
    const canvas = document.getElementById("cvLiteMap");
    if (!canvas) return;
    const ctx = canvas.getContext("2d");
    const markers = JSON.parse(document.getElementById("cvLiteData").textContent)
        .map(m => ({ ...m, u: m.x - m.y, v: (m.x + m.y) / 2 }));
    const info = document.getElementById("cvLiteInfo");
    let scale = 1, cx = 0, cy = 0, drag = null;
    function fit() {
        if (!markers.length) { scale = 1; cx = cy = 0; return; }
        let minU = Infinity, maxU = -Infinity, minV = Infinity, maxV = -Infinity;
        for (const m of markers) {
            minU = Math.min(minU, m.u); maxU = Math.max(maxU, m.u);
            minV = Math.min(minV, m.v); maxV = Math.max(maxV, m.v);
        }
        scale = Math.max(.05, Math.min(20, (canvas.width - 60) / Math.max(1, maxU - minU), (canvas.height - 60) / Math.max(1, maxV - minV)));
        cx = -(minU + maxU) / 2 * scale + canvas.width / 2;
        cy = -(minV + maxV) / 2 * scale + canvas.height / 2;
    }
    function draw() {
        ctx.clearRect(0, 0, canvas.width, canvas.height);
        for (const m of markers) {
            const x = m.u * scale + cx, y = m.v * scale + cy;
            if (x < -8 || x > canvas.width + 8 || y < -8 || y > canvas.height + 8) continue;
            ctx.fillStyle = m.state === "Static" ? "#607c56" : "#245c83";
            ctx.fillRect(x - 2, y - 2, 5, 5);
        }
    }
    function zoom(factor) {
        const old = scale;
        scale = Math.max(.05, Math.min(80, scale * factor));
        cx = canvas.width / 2 + (cx - canvas.width / 2) * scale / old;
        cy = canvas.height / 2 + (cy - canvas.height / 2) * scale / old;
        draw();
    }
    function pos(e) {
        const r = canvas.getBoundingClientRect();
        return { x: (e.clientX-r.left)*canvas.width/r.width, y:(e.clientY-r.top)*canvas.height/r.height };
    }
    canvas.addEventListener("pointerdown", e => {
        if (drag) return;
        const p = pos(e); drag = { ...p, cx, cy, id:e.pointerId, moved:false };
        canvas.setPointerCapture(e.pointerId);
    });
    canvas.addEventListener("pointermove", e => {
        if (!drag || drag.id !== e.pointerId) return;
        const p = pos(e), dx=p.x-drag.x, dy=p.y-drag.y;
        if (Math.abs(dx)+Math.abs(dy)>4) drag.moved=true;
        if (drag.moved) { cx=drag.cx+dx; cy=drag.cy+dy; draw(); }
    });
    canvas.addEventListener("pointerup", e => {
        if (!drag || drag.id !== e.pointerId) return;
        if (!drag.moved) {
            const p=pos(e); let nearest=null, distance=100;
            for (const m of markers) {
                const d=(m.u*scale+cx-p.x)**2+(m.v*scale+cy-p.y)**2;
                if(d<distance){distance=d;nearest=m;}
            }
            info.textContent=nearest ? nearest.name+" · "+nearest.state+" · ID "+nearest.id : "Sin objeto / No object";
        }
        drag=null;
    });
    canvas.addEventListener("pointercancel",()=>{drag=null;});
    document.getElementById("cvLiteZoomIn").onclick=()=>zoom(1.3);
    document.getElementById("cvLiteZoomOut").onclick=()=>zoom(1/1.3);
    document.getElementById("cvLiteCenter").onclick=()=>{fit();draw();};
    fit();draw();
})();
