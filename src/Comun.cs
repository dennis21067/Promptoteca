// Promptoteca - estilo común, portada, créditos y ayuda
using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace Promptoteca
{
    static class Estilo
    {
        public static readonly Color Fondo = Color.FromArgb(232, 243, 255);
        public static readonly Color Tinta = Color.FromArgb(22, 50, 79);
        public static readonly Color Azul = Color.FromArgb(23, 111, 190);
        public static readonly Color Suave = Color.FromArgb(207, 230, 253);
        public static readonly Color Borde = Color.FromArgb(166, 205, 242);
        public static readonly Font Texto = new Font("Segoe UI", 9.75f);
        public static readonly Font Negrita = new Font("Segoe UI Semibold", 9.75f);
        public static readonly Font Titulo = new Font("Segoe UI Light", 20f);

        // --- Tamaño de letra (80 % a 160 %), recordado entre sesiones ---
        public static readonly string DirAjustes = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Promptoteca");
        static int zoom;
        public static int Zoom
        {
            get
            {
                if (zoom == 0)
                {
                    zoom = 100;
                    try
                    {
                        int v;
                        string f = Path.Combine(DirAjustes, "letra.txt");
                        if (File.Exists(f) && int.TryParse(File.ReadAllText(f).Trim(), out v)) zoom = Math.Max(80, Math.Min(160, v));
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                return zoom;
            }
            set
            {
                zoom = Math.Max(80, Math.Min(160, value));
                try { Directory.CreateDirectory(DirAjustes); File.WriteAllText(Path.Combine(DirAjustes, "letra.txt"), zoom.ToString()); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        static void Recoger(Control c, Dictionary<Control, Font> d)
        {
            d[c] = c.Font;
            foreach (Control h in c.Controls) Recoger(h, d);
        }

        /// <summary>Guarda las fuentes originales: deben recogerse todas antes de cambiar ninguna (se heredan).</summary>
        public static Dictionary<Control, Font> Fuentes(Control raiz)
        {
            Dictionary<Control, Font> d = new Dictionary<Control, Font>();
            Recoger(raiz, d);
            return d;
        }

        public static void Letra(Dictionary<Control, Font> originales)
        {
            float k = Zoom / 100f;
            foreach (KeyValuePair<Control, Font> p in originales)
                p.Key.Font = new Font(p.Value.FontFamily, p.Value.Size * k, p.Value.Style);
        }

        /// <summary>Ventanas secundarias: escala a la vez letra y disposición.</summary>
        public static void Ampliar(Form f)
        {
            if (Zoom == 100) return;
            Dictionary<Control, Font> d = Fuentes(f);
            float k = Zoom / 100f;
            f.Scale(new SizeF(k, k));
            Letra(d);
            Rectangle a = Screen.PrimaryScreen.WorkingArea;
            f.ClientSize = new Size(Math.Min(f.ClientSize.Width, a.Width - 40), Math.Min(f.ClientSize.Height, a.Height - 60));
        }

        public static Image Recurso(string nombre)
        {
            // El stream debe permanecer abierto mientras viva la imagen
            return Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream(nombre));
        }

        public static void Preparar(Form f, int ancho, int alto)
        {
            f.SuspendLayout();
            f.AutoScaleDimensions = new SizeF(96f, 96f);
            f.AutoScaleMode = AutoScaleMode.Dpi;
            f.Font = Texto;
            f.ForeColor = Tinta;
            f.BackColor = Fondo;
            f.ClientSize = new Size(ancho, alto);
            f.StartPosition = FormStartPosition.CenterParent;
            try { f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (ArgumentException) { }
        }

        public static void Terminar(Form f)
        {
            f.ResumeLayout(false);
            f.PerformLayout();
            if (!(f is Principal)) Ampliar(f);
        }

        public static Button Boton(string texto, bool principal)
        {
            Button b = new Button();
            b.Text = texto;
            b.AutoSize = true;
            b.MinimumSize = new Size(96, 32);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = principal ? Azul : Borde;
            b.BackColor = principal ? Azul : Color.White;
            b.ForeColor = principal ? Color.White : Tinta;
            b.Cursor = Cursors.Hand;
            b.Margin = new Padding(0, 0, 8, 0);
            return b;
        }

        public static LinkLabel Enlace(string texto, EventHandler accion)
        {
            LinkLabel l = new LinkLabel();
            l.Text = texto;
            l.AutoSize = true;
            l.BackColor = Color.Transparent;
            l.LinkColor = Azul;
            l.ActiveLinkColor = Tinta;
            l.LinkBehavior = LinkBehavior.HoverUnderline;
            l.LinkClicked += delegate(object s, LinkLabelLinkClickedEventArgs e) { accion(s, e); };
            return l;
        }

        public static void Abrir(string destino)
        {
            try { Process.Start(destino); }
            catch (Exception ex) { MessageBox.Show("No se pudo abrir:\n" + destino + "\n\n" + ex.Message, "Promptoteca"); }
        }

        public static PictureBox Imagen(string recurso, int x, int y, int w, int h)
        {
            PictureBox p = new PictureBox();
            p.Image = Recurso(recurso);
            p.SizeMode = PictureBoxSizeMode.Zoom;
            p.BackColor = Color.Transparent;
            p.SetBounds(x, y, w, h);
            return p;
        }

        public static Label Rotulo(string texto, Font fuente, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = texto;
            l.Font = fuente;
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.SetBounds(x, y, w, h);
            return l;
        }
    }

    /// <summary>Formulario con imagen de fondo escalada una sola vez por tamaño (repintado rápido).</summary>
    class FormFondo : Form
    {
        Image original;
        Bitmap cache;

        public FormFondo(string recurso)
        {
            original = Estilo.Recurso(recurso);
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;
            if (cache == null || cache.Width != w || cache.Height != h)
            {
                if (cache != null) cache.Dispose();
                cache = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(cache))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    float k = Math.Max((float)w / original.Width, (float)h / original.Height);
                    g.DrawImage(original, (w - original.Width * k) / 2, (h - original.Height * k) / 2, original.Width * k, original.Height * k);
                }
            }
            e.Graphics.DrawImageUnscaled(cache, 0, 0);
        }
    }

    class Portada : Form
    {
        public Portada()
        {
            Estilo.Preparar(this, 640, 440);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            PictureBox img = Estilo.Imagen("portada.jpg", 0, 0, 640, 360);
            Label t = Estilo.Rotulo("Promptoteca", Estilo.Titulo, 20, 368, 330, 40);
            Label s = Estilo.Rotulo("Trazabilidad de interacciones con IA", Estilo.Texto, 20, 408, 330, 22);
            PictureBox logo = Estilo.Imagen("logo_icb.png", 400, 368, 210, 62);
            Controls.AddRange(new Control[] { img, t, s, logo });
            Timer reloj = new Timer();
            reloj.Interval = 900;
            reloj.Tick += delegate { reloj.Dispose(); Close(); };
            Shown += delegate { reloj.Start(); };
            img.Click += delegate { reloj.Dispose(); Close(); };
            Estilo.Terminar(this);
        }
    }

    class Creditos : FormFondo
    {
        public Creditos() : base("fondo.jpg")
        {
            Estilo.Preparar(this, 460, 450);
            Text = "Créditos";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            Controls.Add(Estilo.Imagen("marca.png", 182, 20, 96, 96));
            Controls.Add(Estilo.Rotulo("Promptoteca 1.1", Estilo.Titulo, 0, 122, 460, 40));
            Controls.Add(Estilo.Rotulo("Desarrollador", Estilo.Texto, 0, 176, 460, 20));
            Controls.Add(Estilo.Rotulo("Dennis Denis Ávila", new Font("Segoe UI Semibold", 13f), 0, 198, 460, 26));
            Controls.Add(Estilo.Rotulo("Instituto Cubano de Biodiversidad", Estilo.Texto, 0, 226, 460, 20));
            LinkLabel mail = Estilo.Enlace("Escribir al desarrollador", delegate { Estilo.Abrir("mailto:dennisdenisavila@gmail.com?subject=Promptoteca"); });
            mail.Location = new Point(150, 252);
            Controls.Add(mail);
            Load += delegate { mail.Left = (ClientSize.Width - mail.Width) / 2; };
            Controls.Add(Estilo.Imagen("logo_icb.png", 100, 292, 260, 130));
            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };
            Estilo.Terminar(this);
        }
    }

    class Ayuda : Form
    {
        const string UrlCE = "https://research-and-innovation.ec.europa.eu/document/download/2b6cf7e5-36ac-41cb-aab5-0d32050143dc_en?filename=ec_rtd_ai-guidelines.pdf";
        const string UrlICMJE = "https://icmje.acponline.org/recommendations/browse/artificial-intelligence/ai-use-by-authors.html";

        public Ayuda()
        {
            Estilo.Preparar(this, 600, 560);
            Text = "Ayuda";
            MinimizeBox = ShowInTaskbar = false;
            MinimumSize = new Size(440, 360);
            TextBox t = new TextBox();
            t.Multiline = true;
            t.ReadOnly = true;
            t.ScrollBars = ScrollBars.Vertical;
            t.BorderStyle = BorderStyle.None;
            t.BackColor = Color.White;
            t.Dock = DockStyle.Fill;
            t.TabStop = false;
            t.Text = string.Join("\r\n", new string[] {
                "PROPÓSITO",
                "Promptoteca conserva, en texto plano y en una carpeta que usted controla, cada solicitud hecha a un sistema de IA: fecha, herramienta, modelo, categoría, texto exacto y, opcionalmente, qué se hizo con la respuesta.",
                "",
                "POR QUÉ IMPORTA",
                "• Transparencia: permite declarar con precisión qué herramientas se usaron y para qué.",
                "• Auditoría: documenta la contribución de la IA frente a la del autor, que responde por el contenido.",
                "• Reproducibilidad limitada: los modelos cambian y no son deterministas. Guardar el prompt no garantiza obtener la misma respuesta; sí permite reconstruir el procedimiento.",
                "",
                "QUÉ DICEN LAS REFERENCIAS",
                "Las directrices vivas de la Comisión Europea y el ERA Forum (4.ª versión, octubre de 2026) piden declarar las herramientas de IA usadas de forma sustancial y su finalidad. Conservar o compartir prompts, registros, versiones y parámetros queda a criterio de los autores, según sea necesario para comprender, reproducir o auditar la investigación. No es, por tanto, una obligación universal.",
                "El ICMJE exige declarar el uso de tecnologías asistidas por IA y describir cómo se emplearon. Compruebe siempre la política de la revista o institución.",
                "",
                "CÓMO USARLA",
                "1. Elija la carpeta (arriba). 2. Ajuste las listas en «Categorías» y «Modelos de IA». 3. Pegue el prompt, indique la IA y pulse Guardar (Ctrl+S); si no elige categoría, se guarda en «Otros». Ctrl+N inicia uno nuevo; F5 relee la carpeta. A− / A+ (o Ctrl y −/+) cambian el tamaño de letra.",
                "Al modificar un registro guardado, prefiera «nueva versión»: el original se conserva.",
                "",
                "LÍMITES Y PRECAUCIONES",
                "La app no captura respuestas ni certifica fechas: los ficheros pueden editarse fuera de ella. Para evidencia sólida, haga copias de seguridad o use control de versiones, y archive las respuestas relevantes. No guarde datos personales, confidenciales ni credenciales."
            });
            t.Select(0, 0);
            Panel cuerpo = new Panel();
            cuerpo.Dock = DockStyle.Fill;
            cuerpo.BackColor = Color.White;
            cuerpo.Padding = new Padding(18, 14, 8, 8);
            cuerpo.Controls.Add(t);
            FlowLayoutPanel pie = new FlowLayoutPanel();
            pie.Dock = DockStyle.Bottom;
            pie.FlowDirection = FlowDirection.TopDown;
            pie.AutoSize = true;
            pie.Padding = new Padding(14, 8, 8, 10);
            pie.Controls.Add(Estilo.Enlace("Comisión Europea: Living guidelines on the responsible use of generative AI in research", delegate { Estilo.Abrir(UrlCE); }));
            pie.Controls.Add(Estilo.Enlace("ICMJE: Use of AI by authors", delegate { Estilo.Abrir(UrlICMJE); }));
            Controls.Add(cuerpo);
            Controls.Add(pie);
            Estilo.Terminar(this);
        }
    }
}
