using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

public static class Treemap
{
    // Subpastas de uma pasta e o retângulo de cada uma. O espaço dos arquivos soltos fica vazio.
    public static List<KeyValuePair<Node, Rect>> Folders(Node folder, Rect area)
    {
        var blocks = folder.Children.Where(c => c.IsFolder && c.Size > 0)
            .Select(c => new KeyValuePair<Node, long>(c, c.Size)).ToList();
        long loose = folder.Size - blocks.Sum(b => b.Value);
        if (loose > 0) blocks.Add(new KeyValuePair<Node, long>(null, loose));
        blocks = blocks.OrderByDescending(b => b.Value).ToList();

        Rect[] rects = Layout(blocks.Select(b => (double)b.Value).ToArray(), area);
        return blocks.Select((b, i) => new KeyValuePair<Node, Rect>(b.Key, rects[i]))
            .Where(b => b.Key != null).ToList();
    }

    // Treemap "squarified": cada fileira cresce enquanto isso deixa os blocos mais próximos de quadrados.
    // sizes precisa estar em ordem decrescente e ter só valores positivos.
    public static Rect[] Layout(double[] sizes, Rect area)
    {
        var result = new Rect[sizes.Length];
        double scale = area.Width * area.Height / sizes.Sum();
        int start = 0;
        while (start < sizes.Length)
        {
            double side = Math.Min(area.Width, area.Height);
            double first = sizes[start] * scale, sum = first;
            int end = start + 1;
            while (end < sizes.Length)
            {
                double next = sizes[end] * scale;
                if (Worst(first, next, sum + next, side) > Worst(first, sizes[end - 1] * scale, sum, side)) break;
                sum += next;
                end++;
            }

            bool column = area.Width >= area.Height;
            double thickness = side > 0 ? sum / side : 0, offset = 0;
            for (int i = start; i < end; i++)
            {
                double length = thickness > 0 ? sizes[i] * scale / thickness : 0;
                result[i] = column
                    ? new Rect(area.X, area.Y + offset, thickness, length)
                    : new Rect(area.X + offset, area.Y, length, thickness);
                offset += length;
            }
            area = column
                ? new Rect(area.X + thickness, area.Y, Math.Max(0, area.Width - thickness), area.Height)
                : new Rect(area.X, area.Y + thickness, area.Width, Math.Max(0, area.Height - thickness));
            start = end;
        }
        return result;
    }

    static double Worst(double largest, double smallest, double sum, double side)
    {
        double s2 = sum * sum, w2 = side * side;
        return Math.Max(w2 * largest / s2, s2 / (w2 * smallest));
    }
}
