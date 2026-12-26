using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;

namespace Enigma.HardCopy.TestSupport;

/// <summary>
/// Puts a view on a window nobody sees, and tells what is on it. For work inside
/// <see cref="HeadlessAvaloniaFixture{TApplication}"/> only.
/// </summary>
public static class HeadlessViewExtensions
{
    extension(Control view)
    {
        /// <summary>Shows the view in a window of its own.</summary>
        /// <param name="width">The window's width.</param>
        /// <param name="height">The window's height.</param>
        /// <returns>The window, laid out and drawn.</returns>
        public async Task<Window> ShowAsync(double width = 1040, double height = 760)
        {
            Window window = view as Window ?? new Window { Content = view };
            window.Width = width;
            window.Height = height;
            window.Show();
            await window.SettleAsync();

            return window;
        }

        /// <summary>Gets the texts a user can see, from the back to the front.</summary>
        /// <returns>The texts.</returns>
        public IReadOnlyList<string> VisibleTexts()
            => [.. view.GetVisualDescendants()
                .OfType<TextBlock>()
                .Where(text => text.IsEffectivelyVisible && text.Bounds is { Width: > 0, Height: > 0 })
                .Select(text => text.Text)
                .OfType<string>()];
    }

    extension(Window window)
    {
        /// <summary>Waits until the bindings, the layout and the short animations are done.</summary>
        /// <returns>A task that ends then.</returns>
        public async Task SettleAsync()
        {
            // The fixture ticks the renderer while this waits.
            for (int turn = 0; turn < 15; turn++)
            {
                await Task.Delay(1);
            }
        }

        /// <summary>Counts the colours on the window: one means that nothing was drawn.</summary>
        /// <returns>How many different colours there are.</returns>
        public int CountColours() => window.Pixels().Colours.Distinct().Count();

        /// <summary>Gets the colour at a point.</summary>
        /// <param name="x">The distance from the left.</param>
        /// <param name="y">The distance from the top.</param>
        /// <returns>The colour.</returns>
        public Color ColourAt(int x, int y)
        {
            (uint[] colours, int width) = window.Pixels();

            return Color.FromUInt32(colours[(y * width) + x]);
        }

        private (uint[] Colours, int Width) Pixels()
        {
            using WriteableBitmap frame = window.CaptureRenderedFrame()
                ?? throw new InvalidOperationException("The window was not drawn.");
            PixelSize size = frame.PixelSize;
            byte[] bytes = new byte[size.Width * size.Height * sizeof(uint)];
            GCHandle handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            try
            {
                frame.CopyPixels(new PixelRect(size), handle.AddrOfPinnedObject(), bytes.Length, size.Width * sizeof(uint));
            }
            finally
            {
                handle.Free();
            }

            // As ARGB numbers, whichever way round the platform keeps the channels.
            uint[] colours = new uint[size.Width * size.Height];
            bool isRgba = frame.Format == PixelFormats.Rgba8888;
            for (int pixel = 0; pixel < colours.Length; pixel++)
            {
                int start = pixel * sizeof(uint);
                (byte red, byte blue) = isRgba ? (bytes[start], bytes[start + 2]) : (bytes[start + 2], bytes[start]);
                colours[pixel] = Color.FromArgb(bytes[start + 3], red, bytes[start + 1], blue).ToUInt32();
            }

            return (colours, size.Width);
        }
    }
}
