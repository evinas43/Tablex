using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace TableX.Controls
{
    // Pone las mesas en sitios al azar sin que se pisen: divide el área en casillas y pone una mesa en cada una.
    // Usa siempre la misma semilla para que las mesas no se muevan cada vez que se redibuja.
    public class RandomPanel : Panel
    {
        public static readonly DependencyProperty SeedProperty =
            DependencyProperty.Register(nameof(Seed), typeof(int), typeof(RandomPanel),
                new FrameworkPropertyMetadata(12345, FrameworkPropertyMetadataOptions.AffectsArrange));

        public int Seed
        {
            get => (int)GetValue(SeedProperty);
            set => SetValue(SeedProperty, value);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
            double maxW = 0, maxH = 0;

            foreach (UIElement child in InternalChildren)
            {
                child.Measure(infinite);
                maxW = Math.Max(maxW, child.DesiredSize.Width);
                maxH = Math.Max(maxH, child.DesiredSize.Height);
            }

            return new Size(
                double.IsInfinity(availableSize.Width) ? maxW * InternalChildren.Count : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? maxH : availableSize.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            int count = InternalChildren.Count;
            if (count == 0)
                return finalSize;

            double itemW = 0, itemH = 0;
            foreach (UIElement child in InternalChildren)
            {
                itemW = Math.Max(itemW, child.DesiredSize.Width);
                itemH = Math.Max(itemH, child.DesiredSize.Height);
            }

            if (itemW <= 0 || itemH <= 0)
                return finalSize;

            int cols = Math.Max(1, (int)(finalSize.Width / itemW));
            int rows = Math.Max(1, (int)(finalSize.Height / itemH));

            // Si no caben todas, las casillas quedan más pequeñas y alguna mesa se puede pisar
            if (cols * rows < count)
            {
                cols = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(count * finalSize.Width / Math.Max(1, finalSize.Height))));
                rows = (int)Math.Ceiling(count / (double)cols);
            }

            double cellW = finalSize.Width / cols;
            double cellH = finalSize.Height / rows;

            // Baraja las casillas
            var random = new Random(Seed);
            var cells = new List<int>(cols * rows);
            for (int i = 0; i < cols * rows; i++)
                cells.Add(i);

            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }

            for (int i = 0; i < count; i++)
            {
                var child = InternalChildren[i];
                int col = cells[i] % cols;
                int row = cells[i] / cols;

                double slackX = Math.Max(0, cellW - child.DesiredSize.Width);
                double slackY = Math.Max(0, cellH - child.DesiredSize.Height);

                double x = col * cellW + random.NextDouble() * slackX;
                double y = row * cellH + random.NextDouble() * slackY;

                // Que no se salga del área
                x = Math.Max(0, Math.Min(x, finalSize.Width - child.DesiredSize.Width));
                y = Math.Max(0, Math.Min(y, finalSize.Height - child.DesiredSize.Height));

                child.Arrange(new Rect(new Point(x, y), child.DesiredSize));
            }

            return finalSize;
        }
    }
}
