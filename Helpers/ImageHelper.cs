using System;
using System.IO;
using Avalonia.Media.Imaging;

namespace MatheeBookingSystem.Helpers;

public static class ImageHelper
{
    public static string ResolveImagePath(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return string.Empty;
        }

        if (Path.IsPathRooted(imagePath))
        {
            return imagePath;
        }

        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, imagePath));
    }

    public static bool TryLoadBitmap(string imagePath, out Bitmap? bitmap)
    {
        bitmap = null;
        var fullPath = ResolveImagePath(imagePath);
        if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath))
        {
            return false;
        }

        bitmap = new Bitmap(fullPath);
        return true;
    }
}

