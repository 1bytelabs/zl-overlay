using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

// Lista as janelas visíveis com título, para o usuário escolher quais monitorar.
internal static class WindowList
{
    internal sealed class Entry
    {
        public string Process, Title;
    }

    private delegate bool EnumProc(IntPtr window, IntPtr parameter);

    public static List<Entry> Open()
    {
        var found = new List<Entry>();
        uint own = (uint)Process.GetCurrentProcess().Id;
        EnumWindows((window, parameter) =>
        {
            if (!IsWindowVisible(window)) return true;
            int length = GetWindowTextLength(window);
            if (length == 0) return true;
            var title = new StringBuilder(length + 1);
            GetWindowText(window, title, title.Capacity);
            uint pid;
            GetWindowThreadProcessId(window, out pid);
            if (pid == 0 || pid == own) return true;
            string name = ProcessName(pid);
            if (name == null) return true;
            found.Add(new Entry { Process = name, Title = title.ToString() });
            return true;
        }, IntPtr.Zero);
        // Uma entrada por processo, para não repetir o mesmo programa com várias janelas
        return found.GroupBy(entry => entry.Process).Select(group => group.First())
            .OrderBy(entry => entry.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static string ProcessName(uint pid)
    {
        try { using (Process process = Process.GetProcessById((int)pid)) return process.ProcessName; }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (System.ComponentModel.Win32Exception) { return null; }
    }

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLength(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder text, int count);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
}
