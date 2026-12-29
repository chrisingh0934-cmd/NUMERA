using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using Numera.Core.Models;

namespace Numera.Desktop.Services;

public sealed class ThemeChangedEventArgs : EventArgs
{
    public ThemeChangedEventArgs(ThemeMode effectiveTheme, Color previousBackgroundColor)
    {
        EffectiveTheme = effectiveTheme;
        PreviousBackgroundColor = previousBackgroundColor;
    }

    public ThemeMode EffectiveTheme { get; }

    public Color PreviousBackgroundColor { get; }
}

/// <summary>Swaps the active theme resource dictionary and resolves the Windows app theme for "System".</summary>
public sealed class ThemeManager
{
    private const string DarkUri = "pack://application:,,,/NUMERA;component/Themes/Dark.xaml";
    private const string LightUri = "pack://application:,,,/NUMERA;component/Themes/Light.xaml";
    private bool _initialized;

    public ThemeMode Preference { get; private set; } = ThemeMode.System;

    public ThemeMode EffectiveTheme { get; private set; } = ThemeMode.Dark;

    public event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

    public static bool IsSystemLightTheme()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            object? value = key?.GetValue("AppsUseLightTheme");
            return value is not int intValue || intValue != 0;
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            return true;
        }
    }

    public static ThemeMode ResolveEffective(ThemeMode preference)
    {
        return preference switch
        {
            ThemeMode.Dark => ThemeMode.Dark,
            ThemeMode.Light => ThemeMode.Light,
            _ => IsSystemLightTheme() ? ThemeMode.Light : ThemeMode.Dark
        };
    }

    public void Apply(ThemeMode preference)
    {
        ThemeMode effective = ResolveEffective(preference);
        if (_initialized && preference == Preference && effective == EffectiveTheme)
        {
            return;
        }

        Application? application = Application.Current;
        if (application is null)
        {
            Preference = preference;
            EffectiveTheme = effective;
            return;
        }

        ResourceDictionaryCollection dictionaries = new(application.Resources.MergedDictionaries);
        int activeIndex = FindThemeDictionaryIndex(dictionaries);
        Color previousBackground = ReadBackgroundColor(dictionaries, activeIndex);

        var replacement = new ResourceDictionary
        {
            Source = new Uri(effective == ThemeMode.Dark ? DarkUri : LightUri, UriKind.Absolute)
        };

        if (activeIndex >= 0)
        {
            dictionaries[activeIndex] = replacement;
        }
        else
        {
            dictionaries.Insert(0, replacement);
        }

        ThemeMode previousEffective = EffectiveTheme;
        Preference = preference;
        EffectiveTheme = effective;
        _initialized = true;

        if (previousEffective != effective)
        {
            ThemeChanged?.Invoke(this, new ThemeChangedEventArgs(effective, previousBackground));
        }
    }

    private static int FindThemeDictionaryIndex(ResourceDictionaryCollection dictionaries)
    {
        for (int i = 0; i < dictionaries.Count; i++)
        {
            string? source = dictionaries[i].Source?.OriginalString;
            if (source is not null
                && (source.EndsWith("Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase)
                    || source.EndsWith("Themes/Light.xaml", StringComparison.OrdinalIgnoreCase)))
            {
                return i;
            }
        }

        return -1;
    }

    private static Color ReadBackgroundColor(ResourceDictionaryCollection dictionaries, int activeIndex)
    {
        try
        {
            if (activeIndex >= 0
                && dictionaries[activeIndex].Contains("WindowBackgroundBrush")
                && dictionaries[activeIndex]["WindowBackgroundBrush"] is SolidColorBrush brush)
            {
                return brush.Color;
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or ResourceReferenceKeyNotFoundException)
        {
            // Fall through to the neutral fallback color.
        }

        return Color.FromRgb(0x10, 0x13, 0x18);
    }

    /// <summary>Small wrapper so the dictionary collection can be passed without exposing WPF collection details elsewhere.</summary>
    private sealed class ResourceDictionaryCollection
    {
        private readonly System.Collections.ObjectModel.Collection<ResourceDictionary> _inner;

        public ResourceDictionaryCollection(System.Collections.ObjectModel.Collection<ResourceDictionary> inner)
        {
            _inner = inner;
        }

        public int Count => _inner.Count;

        public ResourceDictionary this[int index]
        {
            get => _inner[index];
            set => _inner[index] = value;
        }

        public void Insert(int index, ResourceDictionary item)
        {
            _inner.Insert(index, item);
        }
    }
}
