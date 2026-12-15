mergeInto(LibraryManager.library, {
  // 端末のフォントで1文字を描き、R=文字 G=フチ として返す
  BujiniGlyph: function (code, cell, em, dst) {
    var all = Module.bujiniGlyph || (Module.bujiniGlyph = {}), S = all[cell], big = cell > 200;
    if (!S) {
      var c = document.createElement('canvas'); c.width = c.height = cell;
      S = all[cell] = { x: c.getContext('2d', { willReadFrequently: true }) };
    }
    var x = S.x, ch = String.fromCharCode(code);
    x.globalCompositeOperation = 'source-over';
    x.fillStyle = '#000'; x.fillRect(0, 0, cell, cell);
    // Appleの丸ゴシックには太字がなく、ブラウザの疑似的な太字だと漢字が潰れる。標準の太さを線で太らせる
    var ap = /iPhone|iPad|Macintosh/.test(navigator.userAgent);
    x.font = (ap ? "400 " : "900 ") + em + 'px "Hiragino Maru Gothic ProN","Hiragino Sans","BIZ UDPGothic","Yu Gothic UI","Noto Sans CJK JP","Noto Sans JP",sans-serif';
    // タイトル用の大きな文字は、本物の太字をそのまま使い、太らせない
    if (big) x.font = '700 ' + em + 'px "Hiragino Sans","BIZ UDPGothic","Yu Gothic UI","Noto Sans CJK JP","Noto Sans JP",sans-serif';
    x.textAlign = 'center'; x.textBaseline = 'alphabetic'; x.lineJoin = 'round';
    var y = cell / 2 + em * 0.37;
    x.globalCompositeOperation = 'lighter';
    x.strokeStyle = x.fillStyle = '#0f0'; x.lineWidth = em * (big ? 0.2 : 0.27); x.strokeText(ch, cell / 2, y); x.fillText(ch, cell / 2, y);
    x.strokeStyle = x.fillStyle = '#f00'; x.lineWidth = em * (big ? 0.012 : ap ? 0.04 : 0.02); x.strokeText(ch, cell / 2, y); x.fillText(ch, cell / 2, y);
    var d = x.getImageData(0, 0, cell, cell).data;
    for (var j = 0; j < cell; j++) HEAPU8.set(d.subarray(j * cell * 4, (j + 1) * cell * 4), dst + (cell - 1 - j) * cell * 4);
    return Math.max(x.measureText(ch).width / em, 0.25);
  },
  // ノッチなどの安全領域 (0:上 1:下 2:左 3:右) をCSSピクセルで返す
  BujiniSafe: function (i) {
    var s = getComputedStyle(document.getElementById('safe'));
    return parseFloat([s.paddingTop, s.paddingBottom, s.paddingLeft, s.paddingRight][i]) || 0;
  },
  // 押した瞬間を記録する。1フレーム内に離されたタップも取りこぼさない (0:回数 1:横 2:縦、位置は左下が0の割合)
  BujiniTap: function (i) {
    var T = Module.bujiniTap;
    if (!T) {
      T = Module.bujiniTap = [0, 0, 0]; var c = document.getElementById("c");
      c.addEventListener("pointerdown", function (e) { if (!e.isPrimary || e.button > 0) return; var r = c.getBoundingClientRect(); T[0]++; T[1] = (e.clientX - r.left) / r.width; T[2] = 1 - (e.clientY - r.top) / r.height; });
    }
    return T[i];
  },
  // 描画の細かさ(CSSピクセルあたり)の上限を変える。端末本来の値を返す。0なら変えない
  BujiniDpr: function (v) { var n = window.devicePixelRatio || 1; if (v > 0) Module.devicePixelRatio = Math.min(n, v); return n; },
  BujiniHeight: function () { return window.innerHeight; },
  BujiniReady: function () { if (window.bujiniReady) window.bujiniReady(); }
});
