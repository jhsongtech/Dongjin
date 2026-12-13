using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace Dongjin.Classes
{
    /// <summary>
    /// 화면 내용을 여러 쪽으로 나눠 인쇄한다. (거래명세서, 미수금현황, 거래처원장 공용)
    /// FlowDocument의 BlockUIContainer는 쪽을 나누지 못해 한 쪽을 넘는 표가 잘리거나 빠졌다.
    /// </summary>
    public static class PagedPrint
    {
        public static void Print(FrameworkElement toPrint, string jobName)
        {
            PrintDialog printDialog = new PrintDialog();
            // 취소를 눌러도 인쇄되던 문제: ShowDialog()는 bool? 이라 != null 이면 항상 참이었다
            if (printDialog.ShowDialog() != true)
                return;

            var capabilities = printDialog.PrintQueue.GetPrintCapabilities(printDialog.PrintTicket);
            var pageSize = new Size(printDialog.PrintableAreaWidth, printDialog.PrintableAreaHeight);
            var area = capabilities.PageImageableArea;
            Rect imageable = area == null
                ? new Rect(pageSize)
                : new Rect(area.OriginWidth, area.OriginHeight, area.ExtentWidth, area.ExtentHeight);

            FixedDocument fixedDoc = BuildPages(toPrint, pageSize, imageable);
            printDialog.PrintDocument(fixedDoc.DocumentPaginator, jobName);
        }

        // 프린터가 알려준 인쇄 가능 영역보다 실제로 조금 더 못 찍는 기종이 있어 안쪽으로 둔 여백 (약 5mm)
        const double SafeMargin = 20;
        // 쪽 번호 자리
        const double FooterHeight = 24;

        /// <summary>
        /// 전표 화면(toPrint)을 종이 크기에 맞춰 여러 쪽으로 나눈다.
        /// 예전에는 긴 화면을 종이 높이만큼 기계적으로 잘라서, 쪽 경계에 걸린 줄이
        /// 1쪽 아래와 2쪽 위로 반씩 잘려 찍혔다. 이제는 표의 줄 경계에서만 쪽을 나누고,
        /// 표가 다음 쪽으로 이어지면 맨 위에 제목 줄(품명·수량·단가…)을 다시 찍는다.
        /// </summary>
        public static FixedDocument BuildPages(FrameworkElement toPrint, Size pageSize, Rect imageable)
        {
            toPrint.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            toPrint.Arrange(new Rect(new Point(0, 0), toPrint.DesiredSize));
            toPrint.UpdateLayout();
            Size size = toPrint.DesiredSize;

            // 인쇄 가능 영역 안쪽으로 여백을 둔 실제 사용 영역
            Rect usable = imageable;
            if (usable.Width > SafeMargin * 4 && usable.Height > SafeMargin * 4)
                usable.Inflate(-SafeMargin, -SafeMargin);

            // 가로가 종이보다 넓으면 줄여서 찍는다 (양옆이 잘리지 않게)
            double scale = Math.Min(1.0, usable.Width / size.Width);
            double bodyHeight = (usable.Height - FooterHeight) / scale;   // 한 쪽에 들어가는 내용 높이 (화면 단위)

            List<double> breaks = CollectBreakPoints(toPrint, size.Height);
            List<GridBand> grids = CollectGrids(toPrint);

            // 쪽 나누기
            var slices = new List<(double Top, double Bottom, GridBand Header)>();
            double y = 0;
            while (y < size.Height - 0.5)
            {
                // 표 중간에서 시작하는 쪽이면 제목 줄을 다시 찍으므로 그만큼 자리가 줄어든다
                GridBand header = grids.FirstOrDefault(g => y > g.RowsTop + 0.5 && y < g.RowsBottom - 0.5);
                double room = bodyHeight - (header?.HeaderHeight ?? 0);
                double limit = y + room;

                double next = breaks.Where(b => b > y + 0.5 && b <= limit + 0.5).DefaultIfEmpty(double.NaN).Max();
                if (double.IsNaN(next))
                    next = Math.Min(limit, size.Height);   // 한 덩어리가 한 쪽보다 크면 어쩔 수 없이 자른다

                slices.Add((y, next, header));
                y = next;
            }

            var fixedDoc = new FixedDocument();
            fixedDoc.DocumentPaginator.PageSize = pageSize;

            for (int i = 0; i < slices.Count; i++)
            {
                var page = new FixedPage { Width = pageSize.Width, Height = pageSize.Height, Background = Brushes.White };
                double left = usable.Left + (usable.Width - size.Width * scale) / 2;
                double top = usable.Top;

                if (slices[i].Header != null)
                {
                    GridBand g = slices[i].Header;
                    page.Children.Add(MakeSlice(toPrint, size.Width, g.HeaderTop, g.HeaderHeight, scale, left, top));
                    top += g.HeaderHeight * scale;
                }

                page.Children.Add(MakeSlice(toPrint, size.Width, slices[i].Top, slices[i].Bottom - slices[i].Top, scale, left, top));

                if (slices.Count > 1)
                {
                    var footer = new TextBlock
                    {
                        Text = $"{i + 1} / {slices.Count}",
                        FontSize = 12,
                        Foreground = Brushes.Black,
                        Width = usable.Width,
                        TextAlignment = TextAlignment.Center,
                    };
                    FixedPage.SetLeft(footer, usable.Left);
                    FixedPage.SetTop(footer, usable.Bottom - FooterHeight + 4);
                    page.Children.Add(footer);
                }

                var pageContent = new PageContent();
                ((IAddChild)pageContent).AddChild(page);
                fixedDoc.Pages.Add(pageContent);
            }

            return fixedDoc;
        }

        /// <summary>내용의 (top ~ top+height) 부분을 잘라 종이 위 (left, top) 자리에 놓는 조각</summary>
        static Canvas MakeSlice(Visual source, double width, double srcTop, double height, double scale, double left, double top)
        {
            var canvas = new Canvas
            {
                Width = width * scale,
                Height = height * scale,
                Background = new VisualBrush(source)
                {
                    Stretch = Stretch.Fill,
                    TileMode = TileMode.None,
                    ViewboxUnits = BrushMappingMode.Absolute,
                    Viewbox = new Rect(0, srcTop, width, height),
                },
            };
            FixedPage.SetLeft(canvas, left);
            FixedPage.SetTop(canvas, top);
            return canvas;
        }

        /// <summary>표 하나의 위치 (제목 줄과 내용 줄 범위)</summary>
        class GridBand
        {
            public double HeaderTop;
            public double HeaderHeight;
            public double RowsTop;
            public double RowsBottom;
        }

        /// <summary>쪽을 나눠도 되는 높이들: 맨 위 항목들의 위·아래 경계, 표의 각 줄 아래 경계</summary>
        static List<double> CollectBreakPoints(FrameworkElement root, double totalHeight)
        {
            var result = new List<double> { totalHeight };

            if (root is Panel panel)
            {
                foreach (UIElement child in panel.Children)
                {
                    if (child.Visibility != Visibility.Visible) continue;
                    Rect r = BoundsIn(child, root);
                    result.Add(r.Top);
                    result.Add(r.Bottom);
                }
            }

            foreach (DataGridRow row in FindVisualChildren<DataGridRow>(root))
                result.Add(BoundsIn(row, root).Bottom);

            return result;
        }

        static List<GridBand> CollectGrids(FrameworkElement root)
        {
            var result = new List<GridBand>();
            var grids = FindVisualChildren<DataGrid>(root).ToList();
            if (root is DataGrid self)
                grids.Insert(0, self);

            foreach (DataGrid grid in grids)
            {
                var header = FindVisualChildren<System.Windows.Controls.Primitives.DataGridColumnHeadersPresenter>(grid).FirstOrDefault();
                var rows = FindVisualChildren<DataGridRow>(grid).ToList();
                if (header == null || rows.Count == 0) continue;

                Rect h = BoundsIn(header, root);
                result.Add(new GridBand
                {
                    HeaderTop = h.Top,
                    HeaderHeight = h.Height,
                    RowsTop = rows.Min(r => BoundsIn(r, root).Top),
                    RowsBottom = rows.Max(r => BoundsIn(r, root).Bottom),
                });
            }
            return result;
        }

        static Rect BoundsIn(UIElement element, Visual ancestor)
        {
            return element.TransformToAncestor(ancestor).TransformBounds(new Rect(element.RenderSize));
        }

        static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match)
                    yield return match;
                foreach (T descendant in FindVisualChildren<T>(child))
                    yield return descendant;
            }
        }
    }
}
