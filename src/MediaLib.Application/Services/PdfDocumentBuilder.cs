namespace MediaLib.Application.Services;

using System.Globalization;
using System.Text;

/// <summary>
/// Générateur PDF minimaliste (PDF 1.4, Helvetica, WinAnsi) sans dépendance externe :
/// pages A4, titres et lignes de texte, pagination automatique.
/// </summary>
public sealed class PdfDocumentBuilder
{
    private const double LargeurPage = 595;
    private const double HauteurPage = 842;
    private const double Marge = 40;
    private const double LigneHauteur = 16;

    private readonly List<string> _pages = [];
    private readonly List<(string Texte, double X, double Y, double Taille, bool Gras)> _elementsCourants = [];
    private double _y = HauteurPage - Marge;

    public PdfDocumentBuilder Titre(string texte)
    {
        Texte(texte, 16, gras: true);
        Sauter(10);
        return this;
    }

    public PdfDocumentBuilder SousTitre(string texte)
    {
        Texte(texte, 11, gras: true);
        return this;
    }

    public PdfDocumentBuilder Texte(string texte, double taille = 9, bool gras = false)
    {
        if (_y < Marge + LigneHauteur)
        {
            NouvellePage();
        }

        _elementsCourants.Add((texte ?? string.Empty, Marge, _y, taille, gras));
        _y -= LigneHauteur;
        return this;
    }

    public PdfDocumentBuilder LigneTableau(IReadOnlyList<string> cellules, IReadOnlyList<double> largeurs)
    {
        if (_y < Marge + LigneHauteur)
        {
            NouvellePage();
        }

        var x = Marge;
        for (var index = 0; index < cellules.Count && index < largeurs.Count; index++)
        {
            _elementsCourants.Add((Tronquer(cellules[index], largeurs[index]), x, _y, 8, false));
            x += largeurs[index];
        }

        _y -= LigneHauteur;
        return this;
    }

    public PdfDocumentBuilder Sauter(double points)
    {
        _y -= points;
        return this;
    }

    public PdfDocumentBuilder NouvellePage()
    {
        if (_elementsCourants.Count > 0)
        {
            _pages.Add(ConstruireContenu(_elementsCourants));
            _elementsCourants.Clear();
        }

        _y = HauteurPage - Marge;
        return this;
    }

    public byte[] Construire()
    {
        NouvellePage();
        if (_pages.Count == 0)
        {
            _pages.Add(string.Empty);
        }

        return Assembler(_pages);
    }

    private static string Tronquer(string valeur, double largeur)
    {
        // ~1.9 caractères par point en Helvetica 8.
        var max = Math.Max(3, (int)(largeur / 4.4));
        var texte = valeur ?? string.Empty;
        return texte.Length <= max ? texte : texte[..(max - 1)] + "…";
    }

    private static string ConstruireContenu(
        IReadOnlyList<(string Texte, double X, double Y, double Taille, bool Gras)> elements)
    {
        var contenu = new StringBuilder();
        foreach (var (texte, x, y, taille, gras) in elements)
        {
            contenu.Append(gras ? "BT /F2 " : "BT /F1 ")
                .Append(taille.ToString("0", CultureInfo.InvariantCulture))
                .Append(" Tf ")
                .Append(x.ToString("0", CultureInfo.InvariantCulture))
                .Append(' ')
                .Append(y.ToString("0", CultureInfo.InvariantCulture))
                .Append(" Td (")
                .Append(Echapper(texte))
                .Append(") Tj ET\n");
        }

        return contenu.ToString();
    }

    private static string Echapper(string valeur)
    {
        var texte = (valeur ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
        var sb = new StringBuilder(texte.Length);
        foreach (var caractere in texte)
        {
            if (caractere is '(' or ')' or '\\')
            {
                sb.Append('\\');
            }

            sb.Append(caractere);
        }

        return sb.ToString();
    }

    private static byte[] Assembler(List<string> pages)
    {
        var latin1 = Encoding.Latin1;
        var objets = new List<byte[]>
        {
            latin1.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"),
        };

        var kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(index => $"{5 + (index * 2)} 0 R"));
        objets.Add(latin1.GetBytes(
            $"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>"));

        objets.Add(latin1.GetBytes(
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
        objets.Add(latin1.GetBytes(
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));

        foreach (var contenu in pages)
        {
            var indexPage = objets.Count;
            var flux = Encoding.ASCII.GetBytes(contenu);
            var numeroContenu = indexPage + 2;
            objets.Add(latin1.GetBytes(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {LargeurPage:0} {HauteurPage:0}] "
                + $"/Resources << /Font << /F1 3 0 R >> >> /Contents {numeroContenu} 0 R >>"));
            objets.Add(latin1.GetBytes($"<< /Length {flux.Length} >>\nstream\n")
                .Concat(flux)
                .Concat(latin1.GetBytes("\nendstream"))
                .ToArray());
        }

        var sortie = new MemoryStream();
        sortie.Write(latin1.GetBytes("%PDF-1.4\n%\u00E2\u00E3\u00CF\u00D3\n"));

        var offsets = new List<int>(objets.Count);
        for (var index = 0; index < objets.Count; index++)
        {
            offsets.Add((int)sortie.Length);
            sortie.Write(Encoding.ASCII.GetBytes($"{index + 1} 0 obj\n"));
            sortie.Write(objets[index]);
            sortie.Write(latin1.GetBytes("\nendobj\n"));
        }

        var positionXref = (int)sortie.Length;
        var taille = objets.Count + 1;
        var xref = new StringBuilder();
        xref.Append("xref\n0 ").Append(taille).Append('\n');
        xref.Append("0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            xref.Append(offset.ToString("D10", CultureInfo.InvariantCulture))
                .Append(" 00000 n \n");
        }

        xref.Append("trailer\n<< /Size ").Append(taille).Append(" /Root 1 0 R >>\n");
        xref.Append("startxref\n").Append(positionXref).Append("\n%%EOF\n");

        sortie.Write(latin1.GetBytes(xref.ToString()));
        return sortie.ToArray();
    }
}
