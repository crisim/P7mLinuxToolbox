// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Avalonia;
using Avalonia.Dialogs;
using System;

namespace P7mLinuxToolbox.Gui;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();

        // The X11 picker goes through xdg-desktop-portal over D-Bus, which can deny
        // access to the caller ("Unable to open /proc/<pid>/root"). Use Avalonia's
        // in-app chooser on Linux so Browse always works.
        if (OperatingSystem.IsLinux())
            builder = builder.UseManagedSystemDialogs();

        return builder;
    }
}
