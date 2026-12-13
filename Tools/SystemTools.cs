using System.Diagnostics;
using OllamaSharp;
using System;

namespace JarvisApp.Tools;

public class SystemTools
{
    [OllamaTool]
    public static string OpenApp(string appName)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = appName, UseShellExecute = true });
            return $"Приложение {appName} успешно запущено.";
        }
        catch (Exception ex) { return $"Ошибка при запуске {appName}: {ex.Message}"; }
    }

    /// <summary>
    /// Возвращает информацию о количестве свободной оперативной памяти в гигабайтах.
    /// </summary>
    [OllamaTool]
    public static string GetFreeRam()
    {
        try
        {
            var memStatus = new MEMORYSTATUSEX();
            if (NativeMethods.GlobalMemoryStatusEx(memStatus))
            {
                double freeGb = memStatus.ullAvailPhys / 1024.0 / 1024.0 / 1024.0;
                double totalGb = memStatus.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
                double usedGb = totalGb - freeGb;
                return $"Свободно {freeGb:F1} ГБ оперативной памяти (использовано {usedGb:F1} из {totalGb:F1} ГБ).";
            }
            return "Не удалось получить данные о памяти.";
        }
        catch (Exception ex) { return $"Ошибка получения RAM: {ex.Message}"; }
    }

    [OllamaTool]
    public static string GetTime()
    {
        return $"Текущее время: {DateTime.Now:HH:mm}";
    }

    [OllamaTool]
    public static string CloseApp(string appName)
    {
        try
        {
            var processes = System.Diagnostics.Process.GetProcessesByName(appName);
            if (processes.Length == 0) return $"Приложение {appName} не найдено или уже закрыто.";

            foreach (var p in processes)
            {
                p.CloseMainWindow();
                if (!p.WaitForExit(2000)) p.Kill();
            }
            return $"Приложение {appName} успешно закрыто.";
        }
        catch (Exception ex) { return $"Ошибка при закрытии {appName}: {ex.Message}"; }
    }

    /// <summary>
    /// Выключает компьютер с подтверждением пользователя.
    /// </summary>
    [OllamaTool]
    public static string ShutdownPC()
    {
        var result = System.Windows.MessageBox.Show(
            "Вы уверены, что хотите выключить компьютер?",
            "Подтверждение действия",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (result == System.Windows.MessageBoxResult.Yes)
        {
            System.Diagnostics.Process.Start("shutdown", "/s /t 0");
            return "Компьютер выключается.";
        }
        return "Выключение отменено пользователем.";
    }

    /// <summary>
    /// Перезагружает компьютер с подтверждением пользователя.
    /// </summary>
    [OllamaTool]
    public static string RestartPC()
    {
        var result = System.Windows.MessageBox.Show(
            "Вы уверены, что хотите перезагрузить компьютер?",
            "Подтверждение действия",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (result == System.Windows.MessageBoxResult.Yes)
        {
            System.Diagnostics.Process.Start("shutdown", "/r /t 0");
            return "Компьютер перезагружается.";
        }
        return "Перезагрузка отменена пользователем.";
    }
} 

[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Auto)]
public class MEMORYSTATUSEX
{
    public uint dwLength;
    public uint dwMemoryLoad;
    public ulong ullTotalPhys;
    public ulong ullAvailPhys;
    public ulong ullTotalPageFile;
    public ulong ullAvailPageFile;
    public ulong ullTotalVirtual;
    public ulong ullAvailVirtual;
    public ulong ullAvailExtendedVirtual;
    public MEMORYSTATUSEX() { this.dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
}

public static class NativeMethods
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    public static extern bool GlobalMemoryStatusEx([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] MEMORYSTATUSEX lpBuffer);
}