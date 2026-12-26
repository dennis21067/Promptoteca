// Promptoteca - ventana principal
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Promptoteca
{
    class Principal : FormFondo
    {
        const string FCat = "_categorias.cfg", FIas = "_ias.cfg";
        static readonly string Ajuste = Path.Combine(Estilo.DirAjustes, "carpeta.txt");

        string carpeta;
        Registro actual;
        bool sucio, cargando, fechaManual;
        List<Registro> todos = new List<Registro>();
        List<string> categorias = new List<string>(Store.CategoriasBase);

        TreeView arbol = new TreeView();
        TextBox buscar = new TextBox(), modelo = new TextBox(), titulo = new TextBox(), prompt = new TextBox(), notas = new TextBox();
        ComboBox cat = new ComboBox(), ia = new ComboBox();
        DateTimePicker fecha = new DateTimePicker();
        Label estado = new Label();
        LinkLabel enlaceCarpeta;
        Dictionary<Control, Font> fuentes;
        Size baseMinima;
        Action colocarCabecera;

        public Principal() : base("fondo.jpg")
        {
            Estilo.Preparar(this, 1040, 660);
            Text = "Promptoteca";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(860, 560);
            KeyPreview = true;

            TableLayoutPanel raiz = Tabla(2, 3);
            raiz.Dock = DockStyle.Fill;
            raiz.Padding = new Padding(16, 10, 16, 8);
            raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67));
            raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Cabecera: colocación explícita para que logotipo, título y menú compartan eje
            Panel cab = new Panel();
            cab.BackColor = Color.Transparent;
            cab.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cab.Margin = new Padding(0, 0, 0, 4);
            cab.Height = 48;
            PictureBox marca = Estilo.Imagen("marca.png", 0, 0, 46, 46);
            Label nombre = new Label();
            nombre.Text = "Promptoteca"; nombre.Font = Estilo.Titulo; nombre.AutoSize = true; 
            FlowLayoutPanel enlaces = Flujo();
            // Alineados a la derecha; solo si no caben pasan a una segunda línea
            enlaces.AutoSize = false;
            enlaces.FlowDirection = FlowDirection.RightToLeft;
            enlaces.WrapContents = true;
            enlaceCarpeta = Estilo.Enlace("Elegir carpeta…", delegate { ElegirCarpeta(); });
            enlaces.Controls.AddRange(new Control[] {
                Estilo.Enlace("A+", delegate { CambiarLetra(10); }),
                Estilo.Enlace("A−", delegate { CambiarLetra(-10); }),
                Estilo.Enlace("Créditos", delegate { using (Creditos c = new Creditos()) c.ShowDialog(this); }),
                Estilo.Enlace("Ayuda", delegate { using (Ayuda a = new Ayuda()) a.ShowDialog(this); }),
                Estilo.Enlace("Modelos de IA", delegate { EditarIas(); }),
                Estilo.Enlace("Categorías", delegate { EditarCategorias(); }),
                Estilo.Enlace("Abrir carpeta", delegate { if (carpeta != null) Estilo.Abrir(carpeta); }),
                enlaceCarpeta });
            foreach (Control c in enlaces.Controls) c.Margin = new Padding(7, 4, 7, 4);
            cab.Controls.AddRange(new Control[] { marca, nombre, enlaces });
            colocarCabecera = delegate
            {
                Size n = nombre.PreferredSize;
                int hueco = marca.Width / 6;
                int izquierda = marca.Width + hueco + n.Width + hueco;
                Size m = enlaces.GetPreferredSize(new Size(Math.Max(1, cab.Width - izquierda), 0));
                int alto = Math.Max(marca.Height, Math.Max(n.Height, m.Height));
                marca.Location = new Point(0, (alto - marca.Height) / 2);
                nombre.Location = new Point(marca.Width + hueco, (alto - n.Height) / 2);
                enlaces.SetBounds(cab.Width - m.Width, (alto - m.Height) / 2, m.Width, m.Height);
                if (cab.Height != alto) cab.Height = alto;
            };
            cab.Resize += delegate { colocarCabecera(); };
            raiz.Controls.Add(cab, 0, 0); raiz.SetColumnSpan(cab, 2);

            // Biblioteca
            TableLayoutPanel izq = Tabla(1, 3);
            izq.Dock = DockStyle.Fill;
            izq.Margin = new Padding(0, 0, 12, 0);
            izq.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            izq.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            izq.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            buscar.Dock = DockStyle.Top;
            buscar.TextChanged += delegate { Pintar(); };
            arbol.Dock = DockStyle.Fill;
            arbol.BorderStyle = BorderStyle.None;
            arbol.HideSelection = false;
            arbol.ShowNodeToolTips = true;
                        arbol.ForeColor = Estilo.Tinta;
            arbol.BeforeSelect += delegate(object s, TreeViewCancelEventArgs e) { if (!cargando && e.Node.Tag != null && !PuedeDescartar()) e.Cancel = true; };
            arbol.AfterSelect += delegate(object s, TreeViewEventArgs e) { if (!cargando && e.Node.Tag != null) Mostrar((Registro)e.Node.Tag); };
            izq.Controls.Add(Rotulo("Buscar en la biblioteca"), 0, 0);
            izq.Controls.Add(buscar, 0, 1);
            izq.Controls.Add(arbol, 0, 2);
            raiz.Controls.Add(izq, 0, 1);

            // Editor
            TableLayoutPanel der = Tabla(3, 9);
            der.Dock = DockStyle.Fill;
            for (int i = 0; i < 3; i++) der.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            for (int i = 0; i < 9; i++) der.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            der.RowStyles[5] = new RowStyle(SizeType.Percent, 74);
            der.RowStyles[7] = new RowStyle(SizeType.Percent, 26);
            cat.DropDownStyle = ComboBoxStyle.DropDownList;
            fecha.Format = DateTimePickerFormat.Custom;
            fecha.CustomFormat = "dd/MM/yyyy  HH:mm";
            Poner(der, "IA consultada *", ia, 0, 0);
            Poner(der, "Modelo / versión", modelo, 1, 0);
            Poner(der, "Fecha del pedido", fecha, 2, 0);
            Poner(der, "Categoría (opcional)", cat, 0, 2);
            Poner(der, "Título breve (opcional)", titulo, 1, 2);
            der.SetColumnSpan(titulo, 2); der.SetColumnSpan(der.GetControlFromPosition(1, 2), 2);
            Area(der, "Prompt *", prompt, 4);
            prompt.Font = new Font("Consolas", 10f);
            Area(der, "Resultado / notas de verificación (opcional)", notas, 6);
            FlowLayoutPanel botones = Flujo();
            botones.Margin = new Padding(0, 10, 0, 0);
            Button guardar = Estilo.Boton("Guardar", true), nuevo = Estilo.Boton("Nuevo", false), pegar = Estilo.Boton("Pegar", false), copiar = Estilo.Boton("Copiar prompt", false);
            guardar.Click += delegate { Guardar(); };
            nuevo.Click += delegate { Nuevo(); };
            pegar.Click += delegate { prompt.Focus(); Pegar(prompt); };
            copiar.Click += delegate
            {
                if (prompt.TextLength == 0) return;
                try { Clipboard.SetText(prompt.Text); estado.Text = "Prompt copiado al portapapeles."; }
                catch (System.Runtime.InteropServices.ExternalException ex) { Error("El portapapeles está ocupado.", ex); }
            };
            botones.Controls.AddRange(new Control[] { guardar, nuevo, pegar, copiar });
            der.Controls.Add(botones, 0, 8); der.SetColumnSpan(botones, 3);
            raiz.Controls.Add(der, 1, 1);

            estado.Dock = DockStyle.Fill;
            estado.BackColor = Color.Transparent;
            estado.TextAlign = ContentAlignment.MiddleLeft;
            estado.AutoEllipsis = true;
            raiz.Controls.Add(estado, 0, 2); raiz.SetColumnSpan(estado, 2);
            Controls.Add(raiz);

            EventHandler cambio = delegate { if (!cargando) sucio = true; };
            foreach (Control c in new Control[] { modelo, titulo, prompt, notas, ia, cat }) c.TextChanged += cambio;
            fecha.ValueChanged += cambio;
            fecha.ValueChanged += delegate { if (!cargando) fechaManual = true; };
            prompt.KeyDown += PegarTeclado;
            notas.KeyDown += PegarTeclado;

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Control && e.KeyCode == Keys.S) Guardar();
                else if (e.Control && e.KeyCode == Keys.N) Nuevo();
                else if (e.Control && (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus)) CambiarLetra(10);
                else if (e.Control && (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus)) CambiarLetra(-10);
                else if (e.KeyCode == Keys.F5) Recargar();
                else return;
                e.SuppressKeyPress = true;
            };
            FormClosing += delegate(object s, FormClosingEventArgs e) { if (!PuedeDescartar()) e.Cancel = true; };
            Estilo.Terminar(this);

            baseMinima = MinimumSize;   // ya ajustada a los PPP de la pantalla
            fuentes = Estilo.Fuentes(this);
            AplicarLetra();
            Load += delegate { colocarCabecera(); };
            Listas(Store.IasBase);
            Limpiar();
            try { if (File.Exists(Ajuste)) { string c = File.ReadAllText(Ajuste).Trim(); if (Directory.Exists(c)) AbrirCarpeta(c); } }
            catch (IOException ex) { Error("No se pudo leer el ajuste de carpeta.", ex); }
            if (carpeta == null) estado.Text = "Primero elija la carpeta donde se guardarán los prompts (enlace «Elegir carpeta…»).";
        }

        // Normaliza los saltos de línea (texto copiado desde la web puede traer solo LF)
        static void Pegar(TextBox t)
        {
            try
            {
                if (Clipboard.ContainsText())
                    t.SelectedText = Clipboard.GetText().Replace("\r\n", "\n").Replace("\n", "\r\n");
            }
            catch (System.Runtime.InteropServices.ExternalException ex) { Error("El portapapeles está ocupado.", ex); }
        }

        static void PegarTeclado(object s, KeyEventArgs e)
        {
            if ((e.Control && e.KeyCode == Keys.V) || (e.Shift && e.KeyCode == Keys.Insert))
            {
                Pegar((TextBox)s);
                e.SuppressKeyPress = true;
            }
        }

        void CambiarLetra(int paso)
        {
            Estilo.Zoom = Estilo.Zoom + paso;
            AplicarLetra();
            estado.Text = "Tamaño de letra: " + Estilo.Zoom + " %";
        }

        void AplicarLetra()
        {
            SuspendLayout();
            Estilo.Letra(fuentes);
            arbol.ItemHeight = arbol.Font.Height + 7;
            // La ventana mínima crece con la letra, sin exceder la pantalla
            float k = Math.Max(1f, Estilo.Zoom / 100f);
            Rectangle area = Screen.FromControl(this).WorkingArea;
            MinimumSize = new Size(Math.Min((int)(baseMinima.Width * k), area.Width), Math.Min((int)(baseMinima.Height * k), area.Height));
            ResumeLayout(true);
            colocarCabecera();
        }

        static TableLayoutPanel Tabla(int cols, int filas)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = cols; t.RowCount = filas;
            t.BackColor = Color.Transparent;
            t.Margin = Padding.Empty;
            return t;
        }

        static FlowLayoutPanel Flujo()
        {
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.AutoSize = true; f.WrapContents = false;
            f.BackColor = Color.Transparent;
            f.Margin = Padding.Empty;
            return f;
        }

        static Label Rotulo(string s)
        {
            Label l = new Label();
            l.Text = s; l.AutoSize = true; l.Font = Estilo.Negrita;
            l.BackColor = Color.Transparent;
            l.Margin = new Padding(0, 6, 0, 2);
            return l;
        }

        static void Poner(TableLayoutPanel t, string rotulo, Control c, int col, int fila)
        {
            c.Dock = DockStyle.Top;
            c.Margin = new Padding(0, 0, col == 2 ? 0 : 10, 0);
            t.Controls.Add(Rotulo(rotulo), col, fila);
            t.Controls.Add(c, col, fila + 1);
        }

        static void Area(TableLayoutPanel t, string rotulo, TextBox c, int fila)
        {
            Label l = Rotulo(rotulo);
            c.Multiline = true; c.AcceptsReturn = true; c.AcceptsTab = true;
            c.ScrollBars = ScrollBars.Vertical;
            c.MaxLength = int.MaxValue;
            c.BorderStyle = BorderStyle.FixedSingle;
            c.Dock = DockStyle.Fill;
            c.Margin = Padding.Empty;
            t.Controls.Add(l, 0, fila); t.SetColumnSpan(l, 3);
            t.Controls.Add(c, 0, fila + 1); t.SetColumnSpan(c, 3);
        }

        static void Error(string que, Exception ex)
        {
            MessageBox.Show(que + "\n\n" + ex.Message, "Promptoteca", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void Listas(IEnumerable<string> ias)
        {
            bool antes = cargando; cargando = true;
            string c = cat.Text, a = ia.Text;
            cat.Items.Clear(); foreach (string s in categorias) cat.Items.Add(s);
            cat.SelectedIndex = cat.Items.IndexOf(c);
            ia.Items.Clear(); foreach (string s in ias) ia.Items.Add(s);
            ia.Text = a;
            cargando = antes;
        }

        List<string> Ias()
        {
            List<string> l = new List<string>();
            foreach (object o in ia.Items) l.Add((string)o);
            return l;
        }

        bool ElegirCarpeta()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "Carpeta donde se guardarán los prompts";
                if (carpeta != null) d.SelectedPath = carpeta;
                if (d.ShowDialog(this) != DialogResult.OK) return false;
                if (actual != null)
                {
                    if (!PuedeDescartar()) return false;
                    Limpiar();
                }
                try
                {
                    AbrirCarpeta(d.SelectedPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(Ajuste));
                    File.WriteAllText(Ajuste, carpeta);
                    return true;
                }
                catch (Exception ex) { Error("No se pudo usar la carpeta.", ex); return false; }
            }
        }

        public void AbrirCarpeta(string ruta)
        {
            try
            {
                categorias = Store.LeerLista(ruta, FCat, Store.CategoriasBase);
                if (!categorias.Contains(Store.PorDefecto)) categorias.Add(Store.PorDefecto);
                Listas(Store.LeerLista(ruta, FIas, Store.IasBase));
                carpeta = ruta;
                enlaceCarpeta.Text = "Cambiar carpeta…";
                Recargar();
            }
            catch (Exception ex) { Error("No se pudo abrir la carpeta.", ex); }
        }

        void Recargar()
        {
            if (carpeta == null) return;
            try
            {
                int mal;
                todos = Store.LeerTodos(carpeta, out mal);
                Pintar();
                estado.Text = todos.Count + " registros · " + carpeta + (mal > 0 ? " · " + mal + " ficheros no se pudieron leer" : "");
            }
            catch (Exception ex) { Error("No se pudo leer la carpeta.", ex); }
        }

        void Pintar()
        {
            bool antes = cargando; cargando = true;
            string q = buscar.Text.Trim();
            arbol.BeginUpdate();
            arbol.Nodes.Clear();
            List<string> grupos = new List<string>(categorias);
            foreach (Registro r in todos) if (!grupos.Contains(r.Categoria)) grupos.Add(r.Categoria);
            foreach (string g in grupos)
            {
                TreeNode n = new TreeNode();
                foreach (Registro r in todos)
                {
                    if (r.Categoria != g) continue;
                    if (q.Length > 0 && (r.Titulo + "\n" + r.Prompt + "\n" + r.Notas + "\n" + r.IA + " " + r.Modelo + " " + r.Fecha.ToString("dd/MM/yyyy"))
                            .IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                    TreeNode h = new TreeNode(r.Fecha.ToString("dd/MM/yy") + " · " + r.IA + " · " + r.Resumen);
                    h.Tag = r;
                    h.ToolTipText = r.Resumen;
                    n.Nodes.Add(h);
                    if (actual != null && actual.Ruta == r.Ruta) arbol.Tag = h;
                }
                if (q.Length > 0 && n.Nodes.Count == 0) continue;
                n.Text = g + "  (" + n.Nodes.Count + ")";
                arbol.Nodes.Add(n);
                n.Expand();
            }
            arbol.EndUpdate();
            TreeNode sel = arbol.Tag as TreeNode;
            if (sel != null && sel.TreeView == arbol) arbol.SelectedNode = sel;
            else if (arbol.Nodes.Count > 0) arbol.Nodes[0].EnsureVisible();
            cargando = antes;
        }

        void Mostrar(Registro r)
        {
            cargando = true;
            actual = r;
            if (!cat.Items.Contains(r.Categoria)) cat.Items.Add(r.Categoria);
            cat.SelectedItem = r.Categoria;
            ia.Text = r.IA; modelo.Text = r.Modelo; titulo.Text = r.Titulo;
            fecha.Value = r.Fecha < fecha.MinDate ? fecha.MinDate : r.Fecha;
            prompt.Text = r.Prompt; notas.Text = r.Notas;
            cargando = false;
            sucio = false;
            fechaManual = false;
            estado.Text = Path.GetFileName(r.Ruta) + (r.Modificado.HasValue ? " · modificado " + r.Modificado.Value.ToString("dd/MM/yyyy HH:mm") : "");
        }

        void Limpiar()
        {
            cargando = true;
            actual = null;
            arbol.SelectedNode = null;
            arbol.Tag = null;
            cat.SelectedIndex = -1;
            modelo.Clear(); titulo.Clear(); prompt.Clear(); notas.Clear();
            fecha.Value = DateTime.Now;
            cargando = false;
            sucio = false;
            fechaManual = false;
        }

        void Nuevo()
        {
            if (!PuedeDescartar()) return;
            Limpiar();
            prompt.Focus();
            estado.Text = "Nuevo registro.";
        }

        bool PuedeDescartar()
        {
            if (!sucio || (prompt.TextLength == 0 && notas.TextLength == 0)) return true;
            return MessageBox.Show(this, "Hay cambios sin guardar. ¿Descartarlos?", "Promptoteca",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        void Guardar()
        {
            string nombreIa = ia.Text.Trim();
            if (prompt.Text.Trim().Length == 0 || nombreIa.Length == 0)
            {
                MessageBox.Show(this, "Complete el prompt y la IA consultada.", "Promptoteca");
                return;
            }
            if (carpeta == null && !ElegirCarpeta()) return;

            Registro r = new Registro();
            bool version = false;
            if (actual != null)
            {
                if (!sucio) { estado.Text = "No hay cambios que guardar."; return; }
                // Solo se pregunta si cambia el pedido; notas, título o categoría actualizan el mismo registro
                bool otroPedido = prompt.Text.TrimEnd() != actual.Prompt.TrimEnd() || nombreIa != actual.IA || modelo.Text.Trim() != actual.Modelo;
                if (otroPedido)
                {
                    DialogResult d = MessageBox.Show(this,
                        "Ha cambiado el prompt, la IA o el modelo de un registro guardado.\n\nSí: guardar como nueva versión (conserva el original; recomendado).\nNo: sobrescribir el original.",
                        "Promptoteca", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                    if (d == DialogResult.Cancel) return;
                    version = d == DialogResult.Yes;
                }
                if (version) r.VersionDe = Path.GetFileName(actual.Ruta);
                else { r.Ruta = actual.Ruta; r.Guardado = actual.Guardado; r.VersionDe = actual.VersionDe; }
            }
            // Si no se ajustó la fecha a mano, un pedido nuevo se fecha en el momento de guardar
            if ((actual == null || version) && !fechaManual)
            {
                cargando = true; fecha.Value = DateTime.Now; cargando = false;
            }
            r.IA = nombreIa; r.Modelo = modelo.Text.Trim(); r.Titulo = titulo.Text.Trim();
            r.Categoria = cat.SelectedItem == null ? Store.PorDefecto : (string)cat.SelectedItem;
            r.Fecha = fecha.Value;
            r.Prompt = prompt.Text; r.Notas = notas.Text;
            try
            {
                Store.Guardar(carpeta, r);
                if (!ia.Items.Contains(r.IA)) { ia.Items.Add(r.IA); Store.GuardarLista(carpeta, FIas, Ias()); }
                if (!File.Exists(Path.Combine(carpeta, FCat))) Store.GuardarLista(carpeta, FCat, categorias);
                actual = r;
                cargando = true; cat.SelectedItem = r.Categoria; cargando = false;
                sucio = false;
                fechaManual = false;
                buscar.Clear();
                Recargar();
                estado.Text = "Guardado: " + Path.GetFileName(r.Ruta);
            }
            catch (Exception ex) { Error("No se pudo guardar.", ex); }
        }

        void EditarCategorias() { EditarLista(categorias, FCat, true); }

        void EditarIas() { EditarLista(null, FIas, false); }

        void EditarLista(List<string> lista, string fichero, bool esCategoria)
        {
            if (carpeta == null && !ElegirCarpeta()) return;
            if (!PuedeDescartar()) return;
            Limpiar();
            // ElegirCarpeta puede haber sustituido la lista de categorías
            List<string> datos = esCategoria ? categorias : Ias();
            using (EditorLista d = new EditorLista(datos, todos, esCategoria))
            {
                d.Guardar = delegate { Store.GuardarLista(carpeta, fichero, datos); };
                d.Carpeta = carpeta;
                d.ShowDialog(this);
            }
            if (!esCategoria) { ia.Text = ""; Listas(datos); }
            else Listas(Ias());
            Recargar();
        }
    }

    /// <summary>Añadir, renombrar y quitar categorías o modelos de IA.</summary>
    class EditorLista : Form
    {
        public Action Guardar;
        public string Carpeta;
        ListBox lista = new ListBox();
        TextBox nombre = new TextBox();
        List<string> items;

        public EditorLista(List<string> datos, List<Registro> registros, bool esCategoria)
        {
            items = datos;
            Estilo.Preparar(this, 380, 390);
            Text = esCategoria ? "Categorías" : "Modelos de IA";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            lista.SetBounds(16, 16, 348, 270);
            lista.IntegralHeight = false;
            nombre.SetBounds(16, 300, 348, 26);
            Button add = Estilo.Boton("Añadir", true), ren = Estilo.Boton("Renombrar", false), del = Estilo.Boton("Quitar", false);
            add.SetBounds(16, 340, 108, 32); ren.SetBounds(136, 340, 108, 32); del.SetBounds(256, 340, 108, 32);
            lista.SelectedIndexChanged += delegate { if (lista.SelectedItem != null) nombre.Text = (string)lista.SelectedItem; };
            add.Click += delegate { if (Valido(-1)) { items.Add(nombre.Text.Trim()); Aplicar(); nombre.Clear(); } };
            ren.Click += delegate
            {
                int i = lista.SelectedIndex;
                if (i < 0 || !Valido(i)) return;
                string viejo = items[i], nuevo = nombre.Text.Trim();
                if (viejo == nuevo) return;
                if (esCategoria && viejo == Store.PorDefecto) { Aviso("«Otros» es la categoría por defecto y no puede renombrarse."); return; }
                List<Registro> afectados = registros.FindAll(delegate(Registro r) { return (esCategoria ? r.Categoria : r.IA) == viejo; });
                if (afectados.Count > 0)
                {
                    DialogResult d;
                    if (esCategoria)
                        d = MessageBox.Show(this, "Se actualizarán " + afectados.Count + " registros (quedarán marcados como modificados). ¿Continuar?",
                            Text, MessageBoxButtons.OKCancel);
                    else
                        d = MessageBox.Show(this, "Hay " + afectados.Count + " registros con «" + viejo + "».\n\n" +
                            "Sí: corregirlos también (solo si era una errata).\nNo: cambiar únicamente la lista y conservar el historial.",
                            Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                    if (d == DialogResult.Cancel) return;
                    if (d == DialogResult.No) afectados.Clear();
                }
                try
                {
                    foreach (Registro r in afectados)
                    {
                        if (esCategoria) r.Categoria = nuevo; else r.IA = nuevo;
                        Store.Guardar(Carpeta, r);
                    }
                    items[i] = nuevo;
                    Aplicar();
                }
                catch (Exception ex) { Aviso("No se completó el cambio.\n\n" + ex.Message); }
            };
            del.Click += delegate
            {
                int i = lista.SelectedIndex;
                if (i < 0) return;
                if (esCategoria && items[i] == Store.PorDefecto) Aviso("«Otros» es la categoría por defecto y no puede quitarse.");
                else if (esCategoria && registros.Exists(delegate(Registro r) { return r.Categoria == items[i]; }))
                    Aviso("La categoría tiene registros. Renómbrela o reasigne antes esos prompts.");
                else if (items.Count == 1) Aviso("Debe quedar al menos un elemento.");
                else { items.RemoveAt(i); Aplicar(); nombre.Clear(); }
            };
            Controls.AddRange(new Control[] { lista, nombre, add, ren, del });
            Rellenar();
            Estilo.Terminar(this);
        }

        void Aviso(string s) { MessageBox.Show(this, s, Text); }

        // omitir: posición que se renombra (permite cambiar solo mayúsculas)
        bool Valido(int omitir)
        {
            string n = nombre.Text.Trim();
            if (n.Length == 0) return false;
            for (int i = 0; i < items.Count; i++)
                if (i != omitir && string.Equals(items[i], n, StringComparison.CurrentCultureIgnoreCase)) return false;
            return true;
        }

        void Aplicar()
        {
            try { Guardar(); }
            catch (Exception ex) { Aviso(ex.Message); }
            Rellenar();
        }

        void Rellenar()
        {
            lista.Items.Clear();
            foreach (string c in items) lista.Items.Add(c);
        }
    }
}
