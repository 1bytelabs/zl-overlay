// Idiomas da interface: português (pt, padrão), inglês (en) e espanhol (es).
// Os textos da página são trocados pelo próprio texto em português como chave.
// tr(texto) devolve a tradução do idioma atual; o que não estiver na lista fica em português.
(function () {
  // Textos inteiros: português -> [inglês, espanhol]
  var EXACT = {
    'ZL Overlay · Configurações': ['ZL Overlay · Settings', 'ZL Overlay · Configuración'],
    'Métricas': ['Metrics', 'Métricas'],
    'Aparência': ['Appearance', 'Apariencia'],
    'Temas': ['Themes', 'Temas'],
    'Janelas': ['Monitored', 'Ventanas'],
    'monitoradas': ['windows', 'monitorizadas'],
    'Sobre': ['About', 'Acerca de'],
    '♡ Apoiar o projeto': ['♡ Support the project', '♡ Apoyar el proyecto'],
    'ZL Overlay · versão 1.7': ['ZL Overlay · version 1.7', 'ZL Overlay · versión 1.7'],
    'Iniciar com o Windows': ['Start with Windows', 'Iniciar con Windows'],
    'Métricas do overlay': ['Overlay metrics', 'Métricas del overlay'],
    'Desempenho': ['Performance', 'Rendimiento'],
    'FPS atual': ['Current FPS', 'FPS actual'],
    'Gráfico (ms)': ['Graph (ms)', 'Gráfico (ms)'],
    'API gráfica': ['Graphics API', 'API gráfica'],
    'Modelo': ['Model', 'Modelo'],
    'Uso': ['Usage', 'Uso'],
    'Clock atual': ['Current clock', 'Reloj actual'],
    'Clock máx.': ['Max clock', 'Reloj máx.'],
    'Pico medido': ['Measured peak', 'Pico medido'],
    'Temperatura': ['Temperature', 'Temperatura'],
    'Potência': ['Power', 'Potencia'],
    'Uso por núcleo': ['Per-core usage', 'Uso por núcleo'],
    'Núcleos físicos · 12': ['Physical cores · 12', 'Núcleos físicos · 12'],
    'Threads · 24': ['Threads · 24', 'Hilos · 24'],
    'Ventoinha': ['Fan', 'Ventilador'],
    'Tensão': ['Voltage', 'Voltaje'],
    'Carga do controlador de memória': ['Memory controller load', 'Carga del controlador de memoria'],
    'Memória': ['Memory', 'Memoria'],
    'Uso da RAM': ['RAM usage', 'Uso de RAM'],
    'Taxa da RAM': ['RAM speed', 'Velocidad de RAM'],
    'Uso da VRAM': ['VRAM usage', 'Uso de VRAM'],
    'Clock da VRAM': ['VRAM clock', 'Reloj de VRAM'],
    'Sistema e tela': ['System & display', 'Sistema y pantalla'],
    'Hora': ['Time', 'Hora'],
    'Resolução': ['Resolution', 'Resolución'],
    'Disco': ['Disk', 'Disco'],
    'Rede': ['Network', 'Red'],
    'SISTEMA': ['SYSTEM', 'SISTEMA'],
    'Atalho': ['Shortcut', 'Atajo'],
    'Atalho para mostrar ou ocultar': ['Shortcut to show or hide', 'Atajo para mostrar u ocultar'],
    'Clique na caixa e pressione a combinação ou uma tecla F1–F24.': ['Click the box and press the key combination or an F1–F24 key.', 'Haz clic en la casilla y pulsa la combinación o una tecla F1–F24.'],
    'Aplicar': ['Apply', 'Aplicar'],
    'Restaurar padrões': ['Restore defaults', 'Restaurar valores'],
    'Aplicado na prévia': ['Applied in preview', 'Aplicado en la vista previa'],
    'Posição': ['Position', 'Posición'],
    'Canto do overlay': ['Overlay corner', 'Esquina del overlay'],
    'Superior esquerdo': ['Top left', 'Superior izquierda'],
    'Superior direito': ['Top right', 'Superior derecha'],
    'Inferior direito': ['Bottom right', 'Inferior derecha'],
    'Inferior esquerdo': ['Bottom left', 'Inferior izquierda'],
    'Superior direito · Superior esquerdo · Inferior direito · Inferior esquerdo': ['Top right · Top left · Bottom right · Bottom left', 'Superior derecha · Superior izquierda · Inferior derecha · Inferior izquierda'],
    'Margem X (px)': ['Margin X (px)', 'Margen X (px)'],
    'Margem Y (px)': ['Margin Y (px)', 'Margen Y (px)'],
    'Painel': ['Panel', 'Panel'],
    'Largura (px)': ['Width (px)', 'Ancho (px)'],
    '300 a 780 px. Quando estreita, as métricas quebram linha.': ['300 to 780 px. When narrow, metrics wrap to a new line.', '300 a 780 px. Cuando es estrecho, las métricas saltan de línea.'],
    'Opacidade do fundo (%)': ['Background opacity (%)', 'Opacidad del fondo (%)'],
    'Tamanho das informações (px)': ['Info size (px)', 'Tamaño de la información (px)'],
    '9 a 30 px.': ['9 to 30 px.', '9 a 30 px.'],
    'Tamanho dos títulos (px)': ['Title size (px)', 'Tamaño de los títulos (px)'],
    'Tamanho do FPS (px)': ['FPS size (px)', 'Tamaño del FPS (px)'],
    'Altura do gráfico (px)': ['Graph height (px)', 'Altura del gráfico (px)'],
    'Texto em negrito': ['Bold text', 'Texto en negrita'],
    'Cor dos títulos': ['Title color', 'Color de los títulos'],
    'Cor das informações': ['Info color', 'Color de la información'],
    'Cor do FPS': ['FPS color', 'Color del FPS'],
    'Cor do gráfico (frametime)': ['Graph color (frametime)', 'Color del gráfico (frametime)'],
    'Com fundo mais transparente, o texto pode ficar difícil de ler. Escolha uma cor mais forte ou aumente a opacidade.': ['With a more transparent background, text may be hard to read. Choose a stronger color or raise the opacity.', 'Con un fondo más transparente, el texto puede costar más leer. Elige un color más fuerte o sube la opacidad.'],
    'Unidades': ['Units', 'Unidades'],
    'Logotipo do canal': ['Channel logo', 'Logotipo del canal'],
    'Formato': ['Format', 'Formato'],
    'Quadrada': ['Square', 'Cuadrada'],
    'Retangular': ['Rectangular', 'Rectangular'],
    'Quadrada: use 1024 × 1024 px.': ['Square: use 1024 × 1024 px.', 'Cuadrada: usa 1024 × 1024 px.'],
    'Retangular: use 1200 × 400 px.': ['Rectangular: use 1200 × 400 px.', 'Rectangular: usa 1200 × 400 px.'],
    'Arquivo PNG ou JPG': ['PNG or JPG file', 'Archivo PNG o JPG'],
    'Escolher imagem': ['Choose image', 'Elegir imagen'],
    'Nenhum arquivo escolhido': ['No file chosen', 'Ningún archivo elegido'],
    'Não foi possível carregar esta imagem': ['Could not load this image', 'No se pudo cargar esta imagen'],
    'Com fundo transparente ou chapado. Os cantos arredondados do PNG são mantidos.': ['With transparent or solid background. The PNG rounded corners are kept.', 'Con fondo transparente o sólido. Se mantienen las esquinas redondeadas del PNG.'],
    'Remover logotipo': ['Remove logo', 'Quitar logotipo'],
    'Escolha um tema': ['Choose a theme', 'Elige un tema'],
    'ZL Verde': ['ZL Green', 'ZL Verde'],
    'Amarelo': ['Yellow', 'Amarillo'],
    'Fogo': ['Fire', 'Fuego'],
    'Alerta': ['Alert', 'Alerta'],
    'Clássico': ['Classic', 'Clásico'],
    'Limão': ['Lime', 'Lima'],
    'Monocromático': ['Monochrome', 'Monocromático'],
    'ZL Roxo': ['ZL Purple', 'ZL Morado'],
    'Idioma': ['Language', 'Idioma'],
    'Medição': ['Measurement', 'Medición'],
    'Atalho para iniciar ou reiniciar': ['Shortcut to start or restart', 'Atajo para iniciar o reiniciar'],
    'Duração da captura (s)': ['Capture duration (s)', 'Duración de la captura (s)'],
    '5 a 300 s. Com o jogo em foco, pressione o atalho. A medição pausa ao trocar de janela e termina sozinha.': ['5 to 300 s. With the game in focus, press the shortcut. Measurement pauses when you switch windows and ends on its own.', '5 a 300 s. Con el juego en primer plano, pulsa el atajo. La medición se pausa al cambiar de ventana y termina sola.'],
    'Média': ['Average', 'Media'],
    'FPS máximo': ['Max FPS', 'FPS máximo'],
    'Ocultar resultado do overlay': ['Hide result on overlay', 'Ocultar resultado en el overlay'],
    'Mostrar resultado no overlay': ['Show result on overlay', 'Mostrar resultado en el overlay'],
    'Última medição · 20 s': ['Last measurement · 20 s', 'Última medición · 20 s'],
    'FPS médio': ['Average FPS', 'FPS medio'],
    'Pico CPU': ['Peak CPU', 'Pico CPU'],
    'Pico GPU': ['Peak GPU', 'Pico GPU'],
    'Em relação à rodada anterior: máximo +5 FPS · média +4 FPS · 1% low +9 FPS.': ['Compared with the previous round: max +5 FPS · average +4 FPS · 1% low +9 FPS.', 'Respecto a la ronda anterior: máximo +5 FPS · media +4 FPS · 1% low +9 FPS.'],
    'Histórico': ['History', 'Historial'],
    'Nenhuma rodada salva.': ['No rounds saved.', 'No hay rondas guardadas.'],
    'Exportar CSV': ['Export CSV', 'Exportar CSV'],
    'Limpar histórico': ['Clear history', 'Borrar historial'],
    'Marque as rodadas que quer exportar. Sem marcação, exporta todas.': ['Tick the rounds you want to export. If none are ticked, all are exported.', 'Marca las rondas que quieres exportar. Sin marcar, se exportan todas.'],
    'Medindo': ['Measuring', 'Midiendo'],
    'Pausado ou medindo · 11 s restantes': ['Paused or measuring · 11 s left', 'Pausado o midiendo · quedan 11 s'],
    'Pausado': ['Paused', 'Pausado'],
    'Resultados do benchmark': ['Benchmark results', 'Resultados del benchmark'],
    'Use Ctrl+Alt+F9 com o jogo em foco para iniciar a primeira medição.': ['Use Ctrl+Alt+F9 with the game in focus to start the first measurement.', 'Usa Ctrl+Alt+F9 con el juego en primer plano para iniciar la primera medición.'],
    'Janelas monitoradas': ['Monitored windows', 'Ventanas monitorizadas'],
    'Adicionar janela': ['Add window', 'Añadir ventana'],
    'Adicionar janela ▾': ['Add window ▾', 'Añadir ventana ▾'],
    'Fechar lista ▴': ['Close list ▴', 'Cerrar lista ▴'],
    'Atualizar lista': ['Refresh list', 'Actualizar lista'],
    'Monitoradas': ['Monitored', 'Monitorizadas'],
    'Mostrar em todas as janelas': ['Show in all windows', 'Mostrar en todas las ventanas'],
    'Ligado: o overlay aparece em qualquer janela. Desligado: só nas janelas escolhidas. O atalho mostra e oculta nos dois casos.': ['On: the overlay shows in any window. Off: only in the chosen windows. The shortcut shows and hides in both cases.', 'Activado: el overlay aparece en cualquier ventana. Desactivado: solo en las ventanas elegidas. El atajo lo muestra y oculta en ambos casos.'],
    'Versão 1.7': ['Version 1.7', 'Versión 1.7'],
    'Monitor de FPS, tempo de quadro e hardware para quem joga e quem testa.': ['FPS, frame time and hardware monitor for players and testers.', 'Monitor de FPS, tiempo de cuadro y hardware para quien juega y quien prueba.'],
    'Atualizações': ['Updates', 'Actualizaciones'],
    'Você está usando a versão 1.7.': ['You are using version 1.7.', 'Estás usando la versión 1.7.'],
    'Procurar atualização': ['Check for updates', 'Buscar actualización'],
    'Atualizar agora': ['Update now', 'Actualizar ahora'],
    'Procurar ao abrir o programa': ['Check when the program opens', 'Buscar al abrir el programa'],
    'Só avisa; nada é instalado sem você mandar.': ['Only notifies; nothing is installed without your go-ahead.', 'Solo avisa; no se instala nada sin tu permiso.'],
    'Site': ['Website', 'Sitio'],
    'Apoiar': ['Support', 'Apoyar'],
    'Ajude o projeto': ['Help the project', 'Ayuda al proyecto'],
    'Licenças': ['Licenses', 'Licencias'],
    'Componentes': ['Components', 'Componentes'],
    'Um produto 1Byte Labs · gratuito e de código aberto': ['A 1Byte Labs product · free and open source', 'Un producto de 1Byte Labs · gratuito y de código abierto'],
    'Teste as opções à esquerda: o overlay de exemplo à direita muda na hora. Valores ilustrativos.': ['Try the options on the left: the example overlay on the right updates instantly. Illustrative values.', 'Prueba las opciones de la izquierda: el overlay de ejemplo de la derecha cambia al instante. Valores ilustrativos.'],
    'Fechar': ['Close', 'Cerrar'],
    'Branco': ['White', 'Blanco'],
    'Laranja': ['Orange', 'Naranja'],
    'Verde': ['Green', 'Verde'],
    'Ciano': ['Cyan', 'Cian'],
    'Vermelho': ['Red', 'Rojo'],
    'Pressione a combinação…': ['Press the combination…', 'Pulsa la combinación…'],
    'Use Ctrl, Alt ou F1–F24': ['Use Ctrl, Alt or F1–F24', 'Usa Ctrl, Alt o F1–F24'],
    'Verificando…': ['Checking…', 'Comprobando…'],
    'Você já tem a versão mais recente': ['You already have the latest version', 'Ya tienes la versión más reciente'],
    'Não foi possível verificar agora. Confira sua conexão.': ['Could not check right now. Check your connection.', 'No se pudo comprobar ahora. Revisa tu conexión.'],
    'Na prévia, a atualização não é instalada.': ['In the preview, the update is not installed.', 'En la vista previa, la actualización no se instala.'],
    'Abre https://1bytelabs.com.br no navegador.': ['Opens https://1bytelabs.com.br in the browser.', 'Abre https://1bytelabs.com.br en el navegador.'],
    'Abre https://livepix.gg/1bytelabs no navegador.': ['Opens https://livepix.gg/1bytelabs in the browser.', 'Abre https://livepix.gg/1bytelabs en el navegador.'],
    'Licenças e componentes': ['Licenses and components', 'Licencias y componentes'],
    'O ZL Overlay é gratuito. Os componentes de terceiros abaixo vêm junto do programa, cada um com a sua licença.': ['ZL Overlay is free. The third-party components below come with the program, each under its own license.', 'ZL Overlay es gratuito. Los componentes de terceros de abajo vienen con el programa, cada uno con su licencia.'],
    'Site da 1Byte Labs': ['1Byte Labs website', 'Sitio de 1Byte Labs'],
    'Apoiar o projeto': ['Support the project', 'Apoyar el proyecto'],
    'Mostrar / ocultar': ['Show / hide', 'Mostrar / ocultar'],
    'Configurações': ['Settings', 'Configuración'],
    'Sair': ['Exit', 'Salir'],
    'Nova versão disponível:': ['New version available:', 'Nueva versión disponible:'],
    'você tem': ['you have', 'tienes']
  };

  // Trechos dentro de um texto maior (valores de exemplo, histórico, medições)
  var PARTS = [
    ['Núcleos ', 'Cores ', 'Núcleos '],
    ['Núcleo ', 'Core ', 'Núcleo '],
    ['Thread ', 'Thread ', 'Hilo '],
    ['Ventoinha ', 'Fan ', 'Ventilador '],
    ['Ctrl. mem. ', 'Mem. ctrl. ', 'Ctrl. mem. '],
    ['Rodada ', 'Round ', 'Ronda '],
    ['Jogo ', 'Game ', 'Juego '],
    ['Média ', 'Average ', 'Media '],
    ['Máx. ', 'Max. ', 'Máx. '],
    ['Pico ', 'Peak ', 'Pico ']
  ];

  var LANG = 'pt';
  var originals = new WeakMap();      // nó de texto -> texto original em português
  var attrOriginals = new WeakMap();  // elemento -> {atributo: valor original}
  var ATTRS = ['title', 'placeholder', 'aria-label'];

  function idx() { return LANG === 'en' ? 0 : LANG === 'es' ? 1 : -1; }

  // Devolve o texto no idioma atual; em português devolve o próprio texto
  function tr(text) {
    var i = idx();
    if (i < 0 || !text) return text;
    var key = String(text).trim();
    if (EXACT[key]) return text.replace(key, EXACT[key][i]);
    var out = String(text);
    PARTS.forEach(function (p) { out = out.split(p[0]).join(p[1 + i]); });
    return out;
  }

  function translateTextNodes(root) {
    var walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, {
      acceptNode: function (n) {
        var parent = n.parentNode;
        if (!parent || parent.nodeName === 'SCRIPT' || parent.nodeName === 'STYLE') return NodeFilter.FILTER_REJECT;
        return n.nodeValue.trim() ? NodeFilter.FILTER_ACCEPT : NodeFilter.FILTER_REJECT;
      }
    });
    var n;
    while ((n = walker.nextNode())) {
      if (!originals.has(n)) originals.set(n, n.nodeValue);
      var orig = originals.get(n);
      var m = orig.match(/^(\s*)([\s\S]*?)(\s*)$/);
      n.nodeValue = m[1] + tr(m[2]) + m[3];
    }
  }

  function translateAttributes(root) {
    root.querySelectorAll('[title],[placeholder],[aria-label]').forEach(function (el) {
      var saved = attrOriginals.get(el) || {};
      ATTRS.forEach(function (a) {
        if (!el.hasAttribute(a)) return;
        if (!(a in saved)) saved[a] = el.getAttribute(a);
        el.setAttribute(a, tr(saved[a]));
      });
      attrOriginals.set(el, saved);
    });
  }

  // Troca o idioma de toda a página (chamado pelo programa e pelo seletor da aba Temas)
  function applyLang(lang) {
    LANG = lang === 'en' || lang === 'es' ? lang : 'pt';
    document.documentElement.lang = LANG === 'pt' ? 'pt-BR' : LANG;
    translateTextNodes(document.body);
    translateAttributes(document.body);
    document.querySelectorAll('[data-lang]').forEach(function (b) {
      b.classList.toggle('pri', b.dataset.lang === LANG);
    });
    window.dispatchEvent(new CustomEvent('zl-lang', { detail: LANG }));
  }

  window.tr = tr;
  window.zlApplyLang = applyLang;
  window.zlLang = applyLang;
  window.zlCurrentLang = function () { return LANG; };
})();
