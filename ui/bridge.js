// Ponte entre a página de configurações e o programa (WebView2).
// A página é a prévia aprovada; aqui só se liga cada controle às configurações reais.
(function () {
  var style = document.createElement('style');
  style.textContent = 'html,body{height:100%;overflow:hidden}' +
    'body{margin:0;padding:0;display:block;min-height:0;background:#05080d}' +
    '.window{width:100%;max-width:none;height:100%;box-shadow:none;border-radius:0}' +
    '.titlebar{-webkit-user-select:none;user-select:none}' +
    '#bMin,#bMax,#bClose{display:inline-flex;align-items:center;justify-content:center;width:46px;height:32px;cursor:default;transition:background .15s,color .15s}' +
    '#bMin:hover,#bMax:hover{background:rgba(255,255,255,.08)}' +
    '#bClose:hover{background:#e81123;color:#fff}' +
    '#bMin:active,#bMax:active{background:rgba(255,255,255,.14)}' +
    '#bClose:active{background:#f1707a;color:#fff}';
  document.head.appendChild(style);
})();

function post(type, data) {
  if (window.chrome && window.chrome.webview) window.chrome.webview.postMessage({ type: type, data: data || {} });
}
function esc(s) { return String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }

var MON = [];         // processos monitorados (ex.: jogo.exe)
var OPEN = [];        // janelas abertas listadas pelo programa
var logoOff = false;  // logotipo removido pelo usuário
var logoName = '';

// Ajusta um valor de um .step (botões + e −) sem disparar a prévia de novo
function setStep(key, v) {
  document.querySelectorAll('.step[data-key="' + key + '"]').forEach(function (s) {
    s.querySelector('span').textContent = v;
  });
  state[key] = v;
}

// Marca ou desmarca uma caixa dentro de um cartão (ex.: CPU / clk)
function setCard(name, field, on) {
  var idx = FIELDS[name] ? FIELDS[name].indexOf(field) : -1;
  if (idx < 0) return;
  document.querySelectorAll('.card').forEach(function (card) {
    var h = card.querySelector('h4');
    if (!h || h.textContent.trim() !== name) return;
    var cb = card.querySelectorAll('.cb')[idx];
    if (cb) cb.querySelector('i').classList.toggle('on', !!on);
  });
  checked[name + '.' + field] = !!on;
}

function setSwatch(target, value) {
  var v = String(value || '').toLowerCase();
  document.querySelectorAll('.swatches[data-target="' + target + '"] .sw').forEach(function (s) {
    s.classList.toggle('on', s.dataset.tc.toLowerCase() === v);
  });
  state[target] = value;
}

function collect() {
  var dur = document.querySelector('.step[data-key="duration"] span');
  var everywhere = document.querySelector('.cb[data-all] i');
  var startup = document.querySelector('.navstartup i');
  var unit = document.querySelector('[data-unit].pri');
  return {
    checked: checked,
    corner: state.corner,
    mx: state.mx, my: state.my, width: state.width, opacity: state.opacity,
    font: state.font, ts: state.ts, fps: state.fps, gh: state.gh,
    duration: dur ? +dur.textContent : 20,
    bold: !!state.bold,
    ci: state.ci, ct: state.ct, cf: state.cf, cg: state.cg,
    unit: unit ? unit.dataset.unit : 'C',
    theme: currentTheme,
    logoMode: logoOff ? 'none' : logoMode,
    logoW: logoW, logoH: logoH,
    hotVis: document.getElementById('hotVis').textContent,
    hotBench: document.getElementById('hotBench').textContent,
    benchOn: benchOn,
    windows: MON.slice(),
    everywhere: !!(everywhere && everywhere.classList.contains('on')),
    startup: !!(startup && startup.classList.contains('on'))
  };
}

var currentTheme = 'ZL Verde';

// Recebe a configuração salva e preenche todos os controles
function zlInit(c) {
  // Idioma salvo no programa: traduz a página antes de mostrar os valores
  if (c.lang && window.zlApplyLang) window.zlApplyLang(c.lang);
  if (typeof c.autoUpdate === 'boolean' && window.zlSetAutoUpdate) window.zlSetAutoUpdate(c.autoUpdate);
  Object.keys(c.checked || {}).forEach(function (k) {
    var p = k.split('.');
    setCard(p[0], p[1], c.checked[k]);
  });
  state.corner = c.corner;
  document.querySelector('[data-select="corner"]').firstChild.nodeValue = c.corner;
  document.querySelectorAll('[data-menu="corner"] div').forEach(function (o) {
    o.classList.toggle('sel', o.textContent === c.corner);
  });
  setStep('mx', c.mx); setStep('my', c.my); setStep('width', c.width); setStep('opacity', c.opacity);
  setStep('font', c.font); setStep('ts', c.ts); setStep('fps', c.fps); setStep('gh', c.gh);
  setStep('duration', c.duration);
  state.bold = !!c.bold;
  var bi = document.querySelector('.cb[data-bold] i');
  if (bi) bi.classList.toggle('on', !!c.bold);
  setSwatch('ct', c.ct); setSwatch('ci', c.ci); setSwatch('cf', c.cf); setSwatch('cg', c.cg);
  document.querySelectorAll('[data-unit]').forEach(function (x) { x.classList.toggle('pri', x.dataset.unit === c.unit); });
  state.unit = c.unit;
  currentTheme = c.theme || 'ZL Verde';
  logoMode = c.logoMode === 'wide' ? 'wide' : 'sq';
  logoOff = c.logoMode === 'none';
  logoW = c.logoW || (logoMode === 'sq' ? 56 : 168);
  logoH = c.logoH || 56;
  document.querySelectorAll('[data-fmt]').forEach(function (x) { x.classList.toggle('pri', x.dataset.fmt === logoMode); });
  document.getElementById('fmtHint').textContent = logoMode === 'sq' ? 'Quadrada: use 1024 × 1024 px.' : 'Retangular: use 1200 × 400 px.';
  logoName = c.logoName || '';
  document.getElementById('fileName').textContent = logoName || 'Nenhum arquivo escolhido';
  var logo = document.getElementById('logo');
  if (c.logoData) logo.src = c.logoData;
  logo.style.display = logoOff ? 'none' : 'block';
  document.getElementById('hotVis').textContent = c.hotVis;
  document.getElementById('hotBench').textContent = c.hotBench;
  document.getElementById('hotVis').dataset.init = c.hotVis;
  document.getElementById('hotBench').dataset.init = c.hotBench;
  benchOn = !!c.benchOn;
  document.getElementById('benchToggle').textContent = benchOn ? 'Ocultar resultado do overlay' : 'Mostrar resultado no overlay';
  MON = (c.windows || []).slice();
  var ev = document.querySelector('.cb[data-all] i');
  if (ev) ev.classList.toggle('on', !!c.everywhere);
  var st = document.querySelector('.navstartup i');
  if (st) st.classList.toggle('on', !!c.startup);
  renderHist_(c.history || []);
  applyTone(currentTheme);
  renderThemes(currentTheme);
  renderWins();
  placeLogo();
  placeMini();
  render();
}

// Janelas abertas enviadas pelo programa
function zlWindows(list) {
  OPEN = list || [];
  renderWins();
}

// Lista de janelas: as abertas e as monitoradas (a mesma lógica da prévia)
function renderWins() {
  var open = document.getElementById('winList'), mon = document.getElementById('monList');
  var avail = OPEN.filter(function (w) { return MON.indexOf(w.p) < 0; });
  open.innerHTML = avail.map(function (w, i) {
    return '<div class="cb" data-open="' + i + '"><i></i>' + esc(w.t) + ' <span class="hint" style="margin:0 0 0 6px">' + esc(w.p) + '</span></div>';
  }).join('') || '<div class="hint" style="margin:0">Nenhuma janela aberta disponível.</div>';
  mon.innerHTML = MON.length ? MON.map(function (p, i) {
    return '<div class="hint" style="margin:2px 0">' + esc(p) + ' <button class="pill" data-rm="' + i + '" style="height:24px;padding:0 10px;margin-left:6px">Remover</button></div>';
  }).join('') : '<div class="hint" style="margin:0">Nenhuma janela marcada.</div>';
  mon.querySelectorAll('[data-rm]').forEach(function (b) {
    b.addEventListener('click', function () { MON.splice(+b.dataset.rm, 1); renderWins(); });
  });
  open.querySelectorAll('[data-open]').forEach(function (c) {
    c.addEventListener('click', function () { MON.push(avail[+c.dataset.open].p); renderWins(); });
  });
}

// Benchmark ao vivo: estatísticas da última medição e a barra de progresso
function zlBench(s) {
  var stats = document.querySelector('.res .stats');
  var h5 = document.querySelector('.res h5');
  if (s.current && stats) {
    var c = s.current;
    stats.innerHTML =
      '<div class="stat"><small>FPS máximo</small><b>' + c.max + '</b></div>' +
      '<div class="stat"><small>FPS médio</small><b>' + c.avg + '</b></div>' +
      '<div class="stat"><small>1% low</small><b>' + c.low + '</b></div>' +
      '<div class="stat"><small>Pico CPU</small><b>' + c.cpuPeak + '<em>GHz</em></b></div>' +
      '<div class="stat"><small>Pico GPU</small><b>' + c.gpuPeak + '<em>GHz</em></b></div>';
    if (h5) h5.textContent = 'Última medição · ' + c.seconds + ' s';
  }
  document.querySelectorAll('.res').forEach(function (r) {
    var t = r.querySelector('h5');
    if (!t) return;
    if (t.textContent.trim() === 'Medindo') {
      var hint = r.querySelector('.hint');
      if (hint) hint.textContent = s.running ? ((s.paused ? 'Pausado' : 'Medindo') + ' · ' + s.remaining + ' s restantes') : 'Nenhuma medição em andamento.';
      var bar = r.querySelector('.bar i');
      if (bar) bar.style.width = Math.round(s.progress * 100) + '%';
    }
    if (t.textContent.trim() === 'Resultados do benchmark') {
      var rh = r.querySelector('.hint');
      if (rh && s.current) rh.textContent = s.current.name + ' · média ' + s.current.avg + ' FPS · 1% low ' + s.current.low + ' FPS';
    }
  });
}

// Histórico: uma linha por rodada, marcadas para exportar
function renderHist_(list) {
  HIST = list.map(function (r) { return r; });
  renderHist();
}
function zlHistory(list) { renderHist_(list || []); }

function exportCSV() {
  var rows = document.querySelectorAll('#hist .cb');
  var picked = [];
  rows.forEach(function (row, i) {
    if (row.querySelector('i').classList.contains('on') && HIST[i]) picked.push(HIST[i].n);
  });
  post('exportCsv', { rounds: picked });
}

// Temas: escolher um tema muda as cores do programa e de títulos e gráfico
function renderThemes(activeName) {
  document.getElementById('themeGrid').innerHTML = THEMES.map(function (t, i) {
    var dot = function (c) { return '<span style="background:' + c + '"></span>'; };
    return '<div class="theme' + (t.n === activeName ? ' on' : '') + '" data-theme="' + i + '"><b>' + t.n + '</b><div class="dots">' + dot(t.ct) + dot(t.ci) + dot(t.cf) + dot(t.cg) + '</div></div>';
  }).join('');
  document.querySelectorAll('[data-theme]').forEach(function (el) {
    el.addEventListener('click', function () {
      var t = THEMES[+el.dataset.theme];
      currentTheme = t.n;
      setSwatch('ct', t.ct); setSwatch('ci', t.ci); setSwatch('cf', t.cf); setSwatch('cg', t.cg);
      placeMini();
      applyTone(t.n);
      renderThemes(t.n);
      // Avisa o programa para a borda da janela acompanhar o tema na hora
      post('themeColor', { color: t.ct });
    });
  });
}

// Logotipo: o arquivo escolhido é enviado ao programa, que guarda uma cópia
document.getElementById('logoFile').addEventListener('change', function (e) {
  var f = e.target.files[0];
  if (!f) return;
  logoOff = false;
  logoName = f.name;
  var reader = new FileReader();
  reader.onload = function () {
    post('logoFile', { name: f.name, dataUrl: reader.result, mode: logoMode });
    var logo = document.getElementById('logo');
    logo.src = reader.result;
    logo.style.display = 'block';
  };
  reader.readAsDataURL(f);
});
document.querySelectorAll('[data-logo-remove]').forEach(function (b) {
  b.addEventListener('click', function () { logoOff = true; post('logoRemove'); });
});
document.querySelectorAll('[data-fmt]').forEach(function (b) {
  b.addEventListener('click', function () { logoOff = false; });
});

// Aplicar envia tudo ao programa; o programa responde com a mensagem
document.querySelectorAll('[data-apply]').forEach(function (b) {
  b.addEventListener('click', function () { post('apply', collect()); });
});
document.querySelectorAll('[data-refresh]').forEach(function (b) {
  b.addEventListener('click', function () { post('listWindows'); });
});
document.querySelectorAll('[data-add]').forEach(function (b) {
  b.addEventListener('click', function () { post('listWindows'); });
});
document.querySelectorAll('[data-clear]').forEach(function (b) {
  b.addEventListener('click', function () { post('clearHistory'); });
});
document.querySelectorAll('[data-exp]').forEach(function (b) {
  b.addEventListener('click', exportCSV);
});

// Restaurar padrões: só mexe nas opções da aba; o logotipo fica como está
var restoreOriginal = restoreDefaults;
restoreDefaults = function () { restoreOriginal(); post('restoreDone'); };

// Janela sem moldura: arrastar pela barra de título e botões de janela
document.getElementById('titlebar').addEventListener('mousedown', function (e) {
  if (e.target.id === 'bMin' || e.target.id === 'bMax' || e.target.id === 'bClose') return;
  post('drag');
});
document.getElementById('bMin').addEventListener('click', function () { post('min'); });
document.getElementById('bMax').addEventListener('click', function () { post('max'); });
document.getElementById('bClose').addEventListener('click', function () { post('close'); });

// Avisos do programa (sucesso ou erro ao aplicar)
function zlToast(msg, ok) {
  var toasts = document.querySelectorAll('.toast');
  toasts.forEach(function (t) {
    t.textContent = msg;
    t.style.color = ok ? '' : '#ff9f8b';
    t.classList.add('on');
    setTimeout(function () { t.classList.remove('on'); }, 2600);
  });
}

// Página pronta: o programa envia a configuração
window.addEventListener('load', function () { post('ready'); });
