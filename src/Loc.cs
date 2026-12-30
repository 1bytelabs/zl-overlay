using System;
using System.Collections.Generic;

// Textos do programa em português (pt), inglês (en) e espanhol (es).
// A chave é o texto em português; quem não tem tradução cai no próprio português.
internal static class Loc
{
    // "pt", "en" ou "es": definido pelas configurações ao abrir e ao trocar o idioma
    internal static string Lang = "pt";

    private static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
    {
        { "Média", new[] { "Média", "Average", "Media" } },
        { "Máx.", new[] { "Máx.", "Max.", "Máx." } },
        { "Pico CPU", new[] { "Pico CPU", "Peak CPU", "Pico CPU" } },
        { "Pico GPU", new[] { "Pico GPU", "Peak GPU", "Pico GPU" } },
        { "Pausado", new[] { "Pausado", "Paused", "Pausado" } },
        { "Tela cheia exclusiva", new[] { "Tela cheia exclusiva", "Exclusive fullscreen", "Pantalla completa exclusiva" } },
        { "Janela ativa", new[] { "Janela ativa", "Active window", "Ventana activa" } },
        { "Aguardando", new[] { "Aguardando", "Waiting", "Esperando" } },
        { "Aguardando quadros", new[] { "Aguardando quadros", "Waiting for frames", "Esperando cuadros" } },
        { "Captura encerrada", new[] { "Captura encerrada", "Capture ended", "Captura finalizada" } },
        { "Instale o PresentMon para medir FPS", new[] { "Instale o PresentMon para medir FPS", "Install PresentMon to measure FPS", "Instale PresentMon para medir los FPS" } },
        { "FPS requer acesso ETW. Use -Admin.", new[] { "FPS requer acesso ETW. Use -Admin.", "FPS needs ETW access. Run as administrator.", "Los FPS requieren acceso ETW. Ejecute como administrador." } },
        { "Captura ETW indisponível", new[] { "Captura ETW indisponível", "ETW capture unavailable", "Captura ETW no disponible" } },
        { "Formato de captura incompatível", new[] { "Formato de captura incompatível", "Incompatible capture format", "Formato de captura incompatible" } },
        { "Falha ao iniciar o PresentMon", new[] { "Falha ao iniciar o PresentMon", "Failed to start PresentMon", "No se pudo iniciar PresentMon" } },
        { "Configurações", new[] { "Configurações", "Settings", "Configuración" } },
        { "Mostrar / ocultar", new[] { "Mostrar / ocultar", "Show / hide", "Mostrar / ocultar" } },
        { "Sair", new[] { "Sair", "Exit", "Salir" } },
        { "Configurações aplicadas.", new[] { "Configurações aplicadas.", "Settings applied.", "Configuración aplicada." } },
        { "Marque ao menos uma rodada para exportar.", new[] { "Marque ao menos uma rodada para exportar.", "Select at least one run to export.", "Marque al menos una ronda para exportar." } },
        { "Exportado:", new[] { "Exportado:", "Exported:", "Exportado:" } },
        { "Rodada;Jogo;Média FPS;Máx. FPS;1% low;0,1% low;Pico CPU GHz;Pico GPU GHz", new[] { "Rodada;Jogo;Média FPS;Máx. FPS;1% low;0,1% low;Pico CPU GHz;Pico GPU GHz", "Round;Game;Average FPS;Max FPS;1% low;0,1% low;Peak CPU GHz;Peak GPU GHz", "Ronda;Juego;FPS medio;FPS máx.;1% low;0,1% low;Pico CPU GHz;Pico GPU GHz" } },
        { "Escolha atalhos diferentes para as duas ações.", new[] { "Escolha atalhos diferentes para as duas ações.", "Choose different shortcuts for the two actions.", "Elija atajos diferentes para las dos acciones." } },
        { "Um dos atalhos já está em uso ou é reservado pelo Windows.", new[] { "Um dos atalhos já está em uso ou é reservado pelo Windows.", "One of the shortcuts is already in use or reserved by Windows.", "Uno de los atajos ya está en uso o reservado por Windows." } },
        { "Não foi possível salvar as configurações.", new[] { "Não foi possível salvar as configurações.", "Could not save the settings.", "No se pudo guardar la configuración." } },
    };

    internal static string T(string pt)
    {
        string[] row;
        if (!Texts.TryGetValue(pt, out row)) return pt;
        if (Lang == "en") return row[1];
        if (Lang == "es") return row[2];
        return row[0];
    }

    // Normaliza o código de idioma vindo das configurações
    internal static string Normalize(string code)
    {
        return code == "en" || code == "es" ? code : "pt";
    }
}
