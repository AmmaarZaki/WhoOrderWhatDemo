using System.Globalization;
using WhoOrderWhat.Shared.Business;
using WhoOrderWhat.Shared.Documents.Models;
using WhoOrderWhat.Shared.Orders.Representations;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace WhoOrderWhat.Service.Documents;

internal static class InvoiceRenderer
{
    private const double Margin = 50;
    private const double LineHeight = 13;
    private const double CellPadding = 5;
    private const double FooterHeight = 30;
    private const double HeaderRowHeight = LineHeight + CellPadding * 2;
    private const string DeliveryDateFormat = "dd MMM yyyy";
    private const string DeliveryTimeDateFormat = "h:mm tt - dd MMM yyyy";

    private static readonly XColor Primary = XColor.FromArgb(180, 83, 15);
    private static readonly XColor PrimaryDark = XColor.FromArgb(124, 45, 18);
    private static readonly XColor PrimaryTint = XColor.FromArgb(251, 235, 220);
    private static readonly XColor Ink = XColor.FromArgb(46, 32, 25);
    private static readonly XColor Muted = XColor.FromArgb(125, 108, 96);
    private static readonly XColor Zebra = XColor.FromArgb(251, 246, 239);
    private static readonly XColor Border = XColor.FromArgb(228, 215, 201);

    public static byte[] Render(Order order, DemoBusiness seller, IReadOnlyList<ExtraCostModel> extraCosts, DateTime issued)
    {
        var fonts = new DocumentFonts();
        extraCosts ??= [];

        using var document = new PdfDocument();
        document.Info.Title = $"Invoice {order.Number}";
        document.Info.Subject = order.Customer.Name;
        document.Info.Creator = "WhoOrderWhat";

        using (var writer = new PageWriter(document))
        {
            DrawInvoiceHeader(writer, fonts, order, issued);
            DrawParties(writer, fonts, order, seller, "BILL TO", "BILL FROM");

            DrawLineItems(writer, fonts, order);
            DrawTotals(writer, fonts, order, extraCosts);
            DrawNote(writer, fonts, order);
        }

        DrawPageNumbers(document, fonts);

        using var stream = new MemoryStream();
        document.Save(stream);
        return stream.ToArray();
    }

    private static void DrawInvoiceHeader(PageWriter writer, DocumentFonts fonts, Order order, DateTime issued)
    {
        DrawTitleAndReferenceTable(writer, fonts, "INVOICE",
        [
            ("Invoice#", $"INV-{order.Number.ToString(CultureInfo.InvariantCulture)}"),
            ("Date Issued", issued.ToString("dd MMM yyyy", CultureInfo.InvariantCulture))
        ]);
    }

    // Draws the document title on the left and a bordered reference table (label/value rows) on
    // the top right, followed by the accent divider rule.
    private static void DrawTitleAndReferenceTable(
        PageWriter writer,
        DocumentFonts fonts,
        string title,
        IReadOnlyList<(string Label, string Value)> rows)
    {
        var gfx = writer.Gfx;

        gfx.DrawString(
            title,
            fonts.Title,
            new XSolidBrush(PrimaryDark),
            new XRect(writer.Left, writer.Y, writer.ContentWidth, 26),
            XStringFormats.TopLeft);

        const double tableWidth = 200;
        const double labelWidth = 95;
        const double rowHeight = 20;
        var tableLeft = writer.Right - tableWidth;
        var valueLeft = tableLeft + labelWidth;
        var valueWidth = tableWidth - labelWidth;

        var rowY = writer.Y;
        foreach (var (label, value) in rows)
        {
            gfx.DrawRectangle(new XSolidBrush(PrimaryTint), new XRect(tableLeft, rowY, labelWidth, rowHeight));

            gfx.DrawString(
                label,
                fonts.Heading,
                new XSolidBrush(PrimaryDark),
                new XRect(tableLeft + CellPadding, rowY, labelWidth - CellPadding * 2, rowHeight),
                XStringFormats.CenterLeft);

            gfx.DrawString(
                value,
                fonts.Body,
                new XSolidBrush(Ink),
                new XRect(valueLeft + CellPadding, rowY, valueWidth - CellPadding * 2, rowHeight),
                XStringFormats.CenterLeft);

            rowY += rowHeight;
        }

        var tableBottom = writer.Y + rowHeight * rows.Count;
        var pen = new XPen(Border, 0.75);
        gfx.DrawRectangle(pen, new XRect(tableLeft, writer.Y, tableWidth, rowHeight * rows.Count));
        for (var i = 1; i < rows.Count; i++)
            gfx.DrawLine(pen, tableLeft, writer.Y + rowHeight * i, tableLeft + tableWidth, writer.Y + rowHeight * i);
        gfx.DrawLine(pen, valueLeft, writer.Y, valueLeft, tableBottom);

        writer.Y = Math.Max(writer.Y + 30, tableBottom) + 12;
        gfx.DrawLine(new XPen(Primary, 2), writer.Left, writer.Y, writer.Right, writer.Y);
        writer.Y += 20;
    }

    // Customer and seller side by side, each under an accent header bar that mirrors the
    // line-item table header: ORDERED BY / SOLD BY on a purchase order, BILL TO / BILL FROM on an invoice.
    private static void DrawParties(
        PageWriter writer,
        DocumentFonts fonts,
        Order order,
        DemoBusiness seller,
        string leftHeader,
        string rightHeader)
    {
        var customer = order.Customer;
        var customerLines = PartyLines(customer.Name, customer.Address, customer.Email, customer.Phone);
        var sellerLines = PartyLines(seller.Name, seller.Address, seller.Email, seller.PhoneNumber);

        var maxLines = Math.Max(customerLines.Count, sellerLines.Count);
        writer.EnsureSpace(HeaderRowHeight + 6 + maxLines * LineHeight + 18);

        const double gap = 20;
        var columnWidth = (writer.ContentWidth - gap) / 2;
        var top = writer.Y;

        var leftBottom = DrawPartyColumn(writer, fonts, writer.Left, columnWidth, top, leftHeader, customerLines);
        var rightBottom = DrawPartyColumn(writer, fonts, writer.Left + columnWidth + gap, columnWidth, top, rightHeader, sellerLines);

        writer.Y = Math.Max(leftBottom, rightBottom) + 18;
    }

    private static double DrawPartyColumn(
        PageWriter writer,
        DocumentFonts fonts,
        double x,
        double width,
        double top,
        string header,
        IReadOnlyList<(string Text, bool Bold)> lines)
    {
        var gfx = writer.Gfx;

        gfx.DrawRectangle(new XSolidBrush(Primary), new XRect(x, top, width, HeaderRowHeight));
        gfx.DrawString(
            header,
            fonts.Heading,
            XBrushes.White,
            new XRect(x + CellPadding, top + CellPadding, width - CellPadding * 2, LineHeight),
            XStringFormats.TopLeft);

        var y = top + HeaderRowHeight + 6;
        foreach (var (text, bold) in lines)
        {
            var font = bold ? fonts.Heading : fonts.Body;
            foreach (var wrapped in WrapText(gfx, text, font, width - CellPadding * 2))
            {
                gfx.DrawString(
                    wrapped,
                    font,
                    new XSolidBrush(Ink),
                    new XRect(x + CellPadding, y, width - CellPadding * 2, LineHeight),
                    XStringFormats.TopLeft);
                y += LineHeight;
            }
        }

        return y;
    }

    private static List<(string Text, bool Bold)> PartyLines(string title, params string?[] details)
    {
        var lines = new List<(string, bool)> { (title, true) };
        foreach (var detail in details)
        {
            if (!string.IsNullOrWhiteSpace(detail))
                lines.Add((detail!, false));
        }

        return lines;
    }

    private static void DrawLineItems(PageWriter writer, DocumentFonts fonts, Order order)
    {
        // Services carry a delivery time; products only a date. The column widens to
        // "Delivery Date & Time" when at least one service is present to need it.
        var hasService = order.Solutions.Count > 0;
        var columns = ColumnsFor(writer.ContentWidth, hasService);

        writer.EnsureSpace(HeaderRowHeight + LineHeight * 2);
        DrawTableHeader(writer, fonts, columns);

        var zebra = false;

        foreach (var product in order.Products)
        {
            var amount = product.PriceAtOrderCreation * product.Quantity;
            var quantity = product.Quantity.ToString(CultureInfo.InvariantCulture);
            // Products carry a delivery date only.
            var delivery = product.DeliveryDate.ToString(DeliveryDateFormat, CultureInfo.InvariantCulture);
            var cells = new[] { product.Name, delivery, quantity, Money(product.PriceAtOrderCreation), Money(amount) };

            DrawRow(writer, fonts, columns, cells, zebra);
            zebra = !zebra;
        }

        foreach (var solution in order.Solutions)
        {
            var price = Money(solution.PriceAtOrderCreation);
            // Services show the delivery time and date, e.g. "8:00 AM - 09 Jul 2026".
            var delivery = solution.DeliveryDate.ToString(DeliveryTimeDateFormat, CultureInfo.InvariantCulture);
            var cells = new[] { solution.Name, delivery, "1", price, price };

            DrawRow(writer, fonts, columns, cells, zebra);
            zebra = !zebra;
        }

        if (order.Products.Count == 0 && order.Solutions.Count == 0)
        {
            writer.EnsureSpace(LineHeight + CellPadding * 2);
            writer.Gfx.DrawString(
                "No line items.",
                fonts.Body,
                new XSolidBrush(Muted),
                new XRect(writer.Left + CellPadding, writer.Y + CellPadding, writer.ContentWidth, LineHeight),
                XStringFormats.TopLeft);
            writer.Y += LineHeight + CellPadding * 2;
        }

        writer.Gfx.DrawLine(new XPen(Muted, 0.5), writer.Left, writer.Y, writer.Right, writer.Y);
        writer.Y += 6;
    }

    private static void DrawTotals(
        PageWriter writer,
        DocumentFonts fonts,
        Order order,
        IReadOnlyList<ExtraCostModel> extraCosts)
    {
        const double labelWidth = 180;
        const double valueWidth = 130;
        var valueLeft = writer.Right - valueWidth;
        var labelLeft = valueLeft - labelWidth;

        var grandTotal = order.TotalPrice + extraCosts.Sum(cost => cost.Price);

        // A subtotal + each extra cost precede the grand total, but only when there are extras;
        // a plain order shows just the single total line as before.
        writer.EnsureSpace((extraCosts.Count + 2) * LineHeight + 24);

        if (extraCosts.Count > 0)
        {
            DrawSummaryRow(writer, fonts.Body, Ink, Ink, "Subtotal", Money(order.TotalPrice), labelLeft, labelWidth, valueLeft, valueWidth);
            writer.Y += LineHeight + 2;

            foreach (var cost in extraCosts)
            {
                DrawSummaryRow(writer, fonts.Body, Ink, Ink, cost.Name, Money(cost.Price), labelLeft, labelWidth, valueLeft, valueWidth);
                writer.Y += LineHeight + 2;
            }

            writer.Gfx.DrawLine(new XPen(Muted, 0.5), labelLeft, writer.Y, writer.Right, writer.Y);
            writer.Y += 6;
        }

        var label = "Amount Due";
        DrawSummaryRow(writer, fonts.Total, Ink, PrimaryDark, label, Money(grandTotal), labelLeft, labelWidth, valueLeft, valueWidth);
        writer.Y += LineHeight + 22;
    }

    private static void DrawSummaryRow(
        PageWriter writer,
        XFont font,
        XColor labelColor,
        XColor valueColor,
        string label,
        string value,
        double labelLeft,
        double labelWidth,
        double valueLeft,
        double valueWidth)
    {
        writer.Gfx.DrawString(
            label,
            font,
            new XSolidBrush(labelColor),
            new XRect(labelLeft, writer.Y, labelWidth, LineHeight + 4),
            XStringFormats.TopRight);

        writer.Gfx.DrawString(
            value,
            font,
            new XSolidBrush(valueColor),
            new XRect(valueLeft, writer.Y, valueWidth, LineHeight + 4),
            XStringFormats.TopRight);
    }

    private static void DrawNote(PageWriter writer, DocumentFonts fonts, Order order)
    {
        if (string.IsNullOrWhiteSpace(order.Note))
            return;

        var lines = WrapText(writer.Gfx, order.Note, fonts.Body, writer.ContentWidth);
        writer.EnsureSpace((lines.Count + 1) * LineHeight);

        writer.Gfx.DrawString(
            "NOTE",
            fonts.NoteHeading,
            new XSolidBrush(Ink),
            new XRect(writer.Left, writer.Y, writer.ContentWidth, LineHeight),
            XStringFormats.TopLeft);
        writer.Y += LineHeight + 2;

        foreach (var line in lines)
        {
            writer.Gfx.DrawString(
                line,
                fonts.Body,
                new XSolidBrush(Ink),
                new XRect(writer.Left, writer.Y, writer.ContentWidth, LineHeight),
                XStringFormats.TopLeft);
            writer.Y += LineHeight;
        }
    }

    private static void DrawPageNumbers(PdfDocument document, DocumentFonts fonts)
    {
        for (var i = 0; i < document.PageCount; i++)
        {
            var page = document.Pages[i];
            using var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);

            var y = page.Height.Point - Margin + 8;
            gfx.DrawString(
                $"Page {i + 1} of {document.PageCount}",
                fonts.Small,
                new XSolidBrush(Muted),
                new XRect(Margin, y, page.Width.Point - Margin * 2, LineHeight),
                XStringFormats.TopRight);
        }
    }

    private static void DrawTableHeader(PageWriter writer, DocumentFonts fonts, IReadOnlyList<Column> columns)
    {
        writer.Gfx.DrawRectangle(
            new XSolidBrush(Primary),
            new XRect(writer.Left, writer.Y, writer.ContentWidth, HeaderRowHeight));

        var x = writer.Left;
        foreach (var column in columns)
        {
            writer.Gfx.DrawString(
                column.Header,
                fonts.Heading,
                XBrushes.White,
                new XRect(x + CellPadding, writer.Y + CellPadding, column.Width - CellPadding * 2, LineHeight),
                column.RightAligned ? XStringFormats.TopRight : XStringFormats.TopLeft);
            x += column.Width;
        }

        writer.Y += HeaderRowHeight;
    }

    private static void DrawRow(
        PageWriter writer,
        DocumentFonts fonts,
        IReadOnlyList<Column> columns,
        IReadOnlyList<string> cells,
        bool zebra)
    {
        var descriptionLines = WrapText(writer.Gfx, cells[0], fonts.Body, columns[0].Width - CellPadding * 2);
        var rowHeight = descriptionLines.Count * LineHeight + CellPadding * 2;

        if (writer.EnsureSpace(rowHeight))
            DrawTableHeader(writer, fonts, columns);

        if (zebra)
        {
            writer.Gfx.DrawRectangle(
                new XSolidBrush(Zebra),
                new XRect(writer.Left, writer.Y, writer.ContentWidth, rowHeight));
        }

        var x = writer.Left;
        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            var cellRect = new XRect(x + CellPadding, writer.Y + CellPadding, column.Width - CellPadding * 2, LineHeight);
            var format = column.RightAligned ? XStringFormats.TopRight : XStringFormats.TopLeft;

            if (i == 0)
            {
                var lineY = writer.Y + CellPadding;
                foreach (var line in descriptionLines)
                {
                    writer.Gfx.DrawString(
                        line,
                        fonts.Body,
                        new XSolidBrush(Ink),
                        new XRect(x + CellPadding, lineY, column.Width - CellPadding * 2, LineHeight),
                        XStringFormats.TopLeft);
                    lineY += LineHeight;
                }
            }
            else
            {
                writer.Gfx.DrawString(cells[i], fonts.Body, new XSolidBrush(Ink), cellRect, format);
            }

            x += column.Width;
        }

        writer.Y += rowHeight;
    }

    private static IReadOnlyList<Column> ColumnsFor(double contentWidth, bool hasService)
    {
        var delivery = hasService ? 125.0 : 90.0;
        var deliveryHeader = hasService ? "Delivery Date & Time" : "Delivery Date";
        const double quantity = 55;
        const double unit = 75;
        const double amount = 80;
        return
        [
            new Column("Description", contentWidth - delivery - quantity - unit - amount, false),
            new Column(deliveryHeader, delivery, true),
            new Column("Quantity", quantity, true),
            new Column("Unit Price", unit, true),
            new Column("Amount", amount, true)
        ];
    }

    private static List<string> WrapText(XGraphics gfx, string text, XFont font, double maxWidth)
    {
        var lines = new List<string>();
        var current = string.Empty;

        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = current.Length == 0 ? word : $"{current} {word}";
            if (gfx.MeasureString(candidate, font).Width <= maxWidth || current.Length == 0)
            {
                current = candidate;
                continue;
            }

            lines.Add(current);
            current = word;
        }

        if (current.Length > 0)
            lines.Add(current);

        return lines.Count > 0 ? lines : [string.Empty];
    }

    private static string Money(decimal value) =>
        "£" + value.ToString("N2", CultureInfo.InvariantCulture);

    private sealed record Column(string Header, double Width, bool RightAligned);

    /// <summary>Fonts must be built only after the resolver is registered, so the ctor does both.</summary>
    private sealed class DocumentFonts
    {
        public DocumentFonts()
        {
            EmbeddedFontResolver.EnsureRegistered();

            var family = EmbeddedFontResolver.FamilyName;
            Title = new XFont(family, 20, XFontStyleEx.Bold);
            Heading = new XFont(family, 10, XFontStyleEx.Bold);
            Body = new XFont(family, 10);
            Small = new XFont(family, 9);
            // Grand-total row. Kept in the REGULAR face on purpose: some mobile PDF viewers
            // (Samsung Internet, Google Drive) fail to render the embedded bold subset's digit
            // glyphs — which appear only in this one bold row — leaving the total blank on the
            // phone while it renders on desktop. The regular face renders everywhere, so we lean
            // on a larger size + the accent colour for emphasis instead of weight.
            Total = new XFont(family, 15);
            NoteHeading = new XFont(family, 9, XFontStyleEx.Bold | XFontStyleEx.Underline);
        }

        public XFont Title { get; }
        public XFont Heading { get; }
        public XFont Body { get; }
        public XFont Small { get; }
        public XFont Total { get; }
        public XFont NoteHeading { get; }
    }

    /// <summary>Tracks the current page and cursor, spilling onto a new page when a block will not fit.</summary>
    private sealed class PageWriter : IDisposable
    {
        private readonly PdfDocument _document;
        private double _pageWidth;
        private double _pageHeight;

        public PageWriter(PdfDocument document)
        {
            _document = document;
            AddPage();
        }

        public XGraphics Gfx { get; private set; } = null!;
        public double Y { get; set; }

        public double Left => Margin;
        public double Right => _pageWidth - Margin;
        public double ContentWidth => Right - Left;
        private double BottomLimit => _pageHeight - Margin - FooterHeight;

        /// <summary>Breaks to a new page when <paramref name="needed"/> points will not fit. Returns true if it broke.</summary>
        public bool EnsureSpace(double needed)
        {
            if (Y + needed <= BottomLimit)
                return false;

            AddPage();
            return true;
        }

        private void AddPage()
        {
            Gfx?.Dispose();

            var page = _document.AddPage();
            page.Size = PdfSharp.PageSize.A4;
            _pageWidth = page.Width.Point;
            _pageHeight = page.Height.Point;
            Gfx = XGraphics.FromPdfPage(page);
            Y = Margin;
        }

        public void Dispose() => Gfx?.Dispose();
    }
}
