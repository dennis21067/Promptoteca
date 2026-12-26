// Promptoteca - almacenamiento en ficheros de texto plano (un fichero por prompt)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Promptoteca
{
    public class Registro
    {
        public string Ruta, IA = "", Modelo = "", Categoria = "", Titulo = "", Prompt = "", Notas = "", VersionDe = "";
        public DateTime Fecha = DateTime.Now;
        public DateTime? Guardado, Modificado;

        public string Resumen
        {
            get
            {
                string s = Titulo.Length > 0 ? Titulo : Prompt.Trim();
                int n = s.IndexOfAny(new char[] { '\r', '\n' });
                if (n >= 0) s = s.Substring(0, n);
                return s.Length > 60 ? s.Substring(0, 60) + "..." : s;
            }
        }
    }

    public static class Store
    {
        const string Firma = "Promptoteca 1";
        const string MarcaPrompt = "--- PROMPT ---";
        const string MarcaNotas = "--- RESULTADO / NOTAS ---";
        const string FmtFecha = "yyyy-MM-dd HH:mm";
        const string FmtSello = "yyyy-MM-dd HH:mm:ss zzz";
        static readonly Encoding Utf8 = new UTF8Encoding(true);
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static readonly string[] CategoriasBase = { "Investigación", "Redacción científica", "Análisis de datos", "Proyectos y gestión", "Comunicación", "Otros" };
        public const string PorDefecto = "Otros";
        public static readonly string[] IasBase = { "Claude", "ChatGPT", "Gemini", "Copilot", "DeepSeek", "Perplexity", "Qwen", "Kimi", "Grok" };

        static string Crlf(string s) { return (s ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n"); }
        static string Linea(string s) { return (s ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim(); }

        public static List<string> LeerLista(string carpeta, string fichero, string[] porDefecto)
        {
            string ruta = Path.Combine(carpeta, fichero);
            List<string> l = new List<string>();
            if (File.Exists(ruta))
                foreach (string s in File.ReadAllLines(ruta, Encoding.UTF8))
                    if (s.Trim().Length > 0 && !l.Contains(s.Trim())) l.Add(s.Trim());
            if (l.Count == 0) l.AddRange(porDefecto);
            return l;
        }

        public static void GuardarLista(string carpeta, string fichero, List<string> l)
        {
            File.WriteAllLines(Path.Combine(carpeta, fichero), l.ToArray(), Utf8);
        }

        static string Limpio(string s, int max)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in s ?? "")
                b.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 || "<>:\"/\\|?*".IndexOf(c) >= 0 || c == ' ' || char.IsControl(c) ? '-' : c);
            string r = b.ToString().Trim('-', '.');
            if (r.Length > max) r = r.Substring(0, max);
            return r.Length == 0 ? "sin-dato" : r;
        }

        static string RutaLibre(string carpeta, Registro r)
        {
            string baseN = Limpio(r.Categoria, 30) + "__" + r.Fecha.ToString("yyyy-MM-dd_HHmm", Inv) + "__" + Limpio(r.IA, 20);
            string ruta = Path.Combine(carpeta, baseN + ".txt");
            for (int i = 2; File.Exists(ruta); i++)
                ruta = Path.Combine(carpeta, baseN + "_" + i + ".txt");
            return ruta;
        }

        /// <summary>Si r.Ruta es null crea un fichero nuevo; si no, sobrescribe y sella la modificación.</summary>
        public static void Guardar(string carpeta, Registro r)
        {
            string anterior = r.Ruta;
            if (anterior == null) { r.Guardado = DateTime.Now; r.Modificado = null; }
            else r.Modificado = DateTime.Now;

            StringBuilder b = new StringBuilder();
            b.Append(Firma).Append("\r\n");
            b.Append("Fecha: ").Append(r.Fecha.ToString(FmtFecha, Inv)).Append("\r\n");
            b.Append("IA: ").Append(Linea(r.IA)).Append("\r\n");
            b.Append("Modelo: ").Append(Linea(r.Modelo)).Append("\r\n");
            b.Append("Categoria: ").Append(Linea(r.Categoria)).Append("\r\n");
            b.Append("Titulo: ").Append(Linea(r.Titulo)).Append("\r\n");
            b.Append("Guardado: ").Append(Sello(r.Guardado)).Append("\r\n");
            b.Append("Modificado: ").Append(Sello(r.Modificado)).Append("\r\n");
            b.Append("VersionDe: ").Append(Linea(r.VersionDe)).Append("\r\n");
            b.Append(MarcaPrompt).Append("\r\n").Append(Crlf(r.Prompt)).Append("\r\n");
            b.Append(MarcaNotas).Append("\r\n").Append(Crlf(r.Notas).Replace(MarcaNotas, "- resultado / notas -"));

            // El nombre es un identificador estable: no cambia al editar o recategorizar
            string destino = anterior ?? RutaLibre(carpeta, r);
            string tmp = destino + ".tmp";
            File.WriteAllText(tmp, b.ToString(), Utf8);
            if (File.Exists(destino)) File.Replace(tmp, destino, null);
            else File.Move(tmp, destino);
            r.Ruta = destino;
        }

        static string Sello(DateTime? d) { return d.HasValue ? d.Value.ToString(FmtSello, Inv) : ""; }

        static DateTime? LeerSello(string s)
        {
            DateTimeOffset d;
            if (DateTimeOffset.TryParseExact(s, FmtSello, Inv, DateTimeStyles.None, out d)) return d.LocalDateTime;
            return null;
        }

        /// <summary>Devuelve null si el fichero no es un registro de Promptoteca.</summary>
        public static Registro Leer(string ruta)
        {
            string t = Crlf(File.ReadAllText(ruta, Encoding.UTF8));
            if (!t.StartsWith(Firma)) return null;
            int p = t.IndexOf("\r\n" + MarcaPrompt + "\r\n", StringComparison.Ordinal);
            int n = t.LastIndexOf("\r\n" + MarcaNotas + "\r\n", StringComparison.Ordinal);
            if (p < 0 || n < p) return null;
            Registro r = new Registro();
            r.Ruta = ruta;
            foreach (string linea in t.Substring(0, p).Split(new string[] { "\r\n" }, StringSplitOptions.None))
            {
                int i = linea.IndexOf(':');
                if (i < 0) continue;
                string k = linea.Substring(0, i), v = linea.Substring(i + 1).Trim();
                DateTime d;
                if (k == "Fecha") { if (DateTime.TryParseExact(v, FmtFecha, Inv, DateTimeStyles.None, out d)) r.Fecha = d; }
                else if (k == "IA") r.IA = v;
                else if (k == "Modelo") r.Modelo = v;
                else if (k == "Categoria") r.Categoria = v;
                else if (k == "Titulo") r.Titulo = v;
                else if (k == "Guardado") r.Guardado = LeerSello(v);
                else if (k == "Modificado") r.Modificado = LeerSello(v);
                else if (k == "VersionDe") r.VersionDe = v;
            }
            int ini = p + MarcaPrompt.Length + 4;
            r.Prompt = n > ini ? t.Substring(ini, n - ini) : "";
            r.Notas = t.Substring(n + MarcaNotas.Length + 4);
            return r;
        }

        public static List<Registro> LeerTodos(string carpeta, out int ilegibles)
        {
            List<Registro> l = new List<Registro>();
            ilegibles = 0;
            foreach (string f in Directory.GetFiles(carpeta, "*.txt"))
            {
                try { Registro r = Leer(f); if (r != null) l.Add(r); }
                catch (IOException) { ilegibles++; }
                catch (UnauthorizedAccessException) { ilegibles++; }
            }
            l.Sort(delegate(Registro a, Registro b) { return b.Fecha.CompareTo(a.Fecha); });
            return l;
        }

        /// <summary>Prueba de ida y vuelta usada por la compilación automática (--selftest).</summary>
        public static int AutoPrueba()
        {
            string d = Path.Combine(Path.GetTempPath(), "promptoteca_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            try
            {
                Registro r = new Registro();
                r.IA = "Claude"; r.Categoria = "Análisis: datos/ñ"; r.Prompt = "línea 1\n" + MarcaNotas + "\nlínea 3\n"; r.Notas = "ok";
                Guardar(d, r);
                Registro x = Leer(r.Ruta);
                if (x == null || x.Prompt != Crlf(r.Prompt) || x.Notas != "ok" || x.Categoria != r.Categoria || x.Guardado == null) return 1;
                Registro y = new Registro(); y.IA = r.IA; y.Categoria = r.Categoria; y.Fecha = r.Fecha;
                Guardar(d, y);
                x.Categoria = "Otra"; Guardar(d, x);
                int mal; List<Registro> todos = LeerTodos(d, out mal);
                return todos.Count == 2 && mal == 0 && x.Modificado != null ? 0 : 2;
            }
            finally { Directory.Delete(d, true); }
        }
    }
}
