using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Atalasoft.PdfDoc.Generating.Shapes;
using Atalasoft.PdfDoc.Geometry;
using Atalasoft.PdfDoc.Generating;
using System.IO;
using Atalasoft.Imaging;
using Atalasoft.Imaging.Codec;
using Atalasoft.Imaging.Codec.Pdf;
using Atalasoft.PdfDoc.Generating.Rendering;
using Atalasoft.Imaging.WinControls;
using Atalasoft.PdfDoc.Generating.ResourceHandling;

namespace DotPdfTemplateGenerator
{
    public partial class Form1 : Form
    {
        GlobalResources _savedResources;

        private String LastFileName { get; set; }
        private bool _isDirty = false;
        
        public bool IsDirty
        {
            get { return _isDirty; }
            set { 
                _isDirty = value;
                if (!_isDirty && this.Text.EndsWith("*"))
                {
                    this.Text = this.Text.Substring(0, this.Text.Length - 1);
                }
                else if (_isDirty && !this.Text.EndsWith("*"))
                {
                    this.Text = this.Text + "*";
                }
            }
        }

        public Form1()
        {
            // This is done so imported PDFs exactly match the internal pdf resolution settings of 72 dpi
            PdfDecoder decoder = new PdfDecoder();
            decoder.Resolution = 72;
            RegisteredDecoders.Decoders.Add(decoder);

            InitializeComponent();

            RectangleSelection selection = new RectangleSelection();
            selection.Parent = imageViewer1;
            selection.Pen.Color = Color.Black;
            selection.Persist = true;

            imageViewer1.Selection = selection;

            LastFileName = "";

            RenderInWindow();
        }

        #region Buttons
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            try
            {
                if (keyData == (Keys.Control | Keys.S))
                {
                    SaveDocument();
                }
                else if (keyData == (Keys.Control | Keys.O))
                {
                    OpenDocument();
                }
                else if (keyData == (Keys.Control | Keys.M))
                {
                using (Stream st = File.OpenRead(@"C:\Users\lfranco\Documents\invoice-template.pdf"))
                {
                    // asdfas
                    PdfGeneratedDocument doc = new PdfGeneratedDocument(null, null, st);
                    PdfGeneratedPage page = doc.Pages[0] as PdfGeneratedPage;
                    PdfTextLine field = page.DrawingList.Find((p) => { return p.Name == "InvoiceNum"; }) as PdfTextLine;
                    field.Text = "Invoice# 2333-ASFD-45443";
                    doc.Save(@"C:\Users\lfranco\Documents\invoice-2333-ASFD-45443.pdf");
                }
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void AddPdfShapeWrapper(BaseWrapper wrap)
        {
            listBox1.Items.Insert(0, wrap);
            RenderInWindow();
            listBox1.SelectedItem = wrap;
            IsDirty = true;
        }

        private void RectangleButton_Click(object sender, EventArgs e)
        {
            try
            {
                PdfRectangleWrapper wrap = new PdfRectangleWrapper();
                SetNewObjectPosition(wrap);
                AddPdfShapeWrapper(wrap);                
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void ShowError(Exception ex)
        {
            MessageBox.Show("There was an unexpected error: "+ ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void SetNewObjectPosition(BaseWrapper wrap)
        {
            double height = wrap.ClickBounds.Height;
            double startX = 0, startY = 0;

            BaseWrapper selectedItem = listBox1.SelectedItem as BaseWrapper;
            if (selectedItem != null)
            {
                Point pdfPosition = Utils.InvertPoint(new Point(selectedItem.ClickBounds.Left, selectedItem.ClickBounds.Bottom));
                startX = pdfPosition.X;
                startY = pdfPosition.Y;
            }
            PdfGeneratedPage page = PdfDefaultPages.Letter;
            float offset = 18.0f;
            PointF p = new PointF((float)startX+offset, (float)(page.MediaBox.Top - height)-offset-(float)startY);
            wrap.Bottom = p.Y;
            wrap.Left = p.X;
        }


        private void TextLineButton_Click(object sender, EventArgs e)
        {
            try 
            {
                PdfTextLineWrapper wrap = new PdfTextLineWrapper();                
                SetNewObjectPosition(wrap);
                AddPdfShapeWrapper(wrap);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void TextBoxButton_Click(object sender, EventArgs e)
        {
            try
            {
                PdfTextBoxWrapper wrap = new PdfTextBoxWrapper();
                SetNewObjectPosition(wrap);
                AddPdfShapeWrapper(wrap);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void RemoveObjectButton_Click(object sender, EventArgs e)
        {
            try
            {
                listBox1.Items.Remove(listBox1.SelectedItem);
                imageViewer1.Selection.Active = false;
                imageViewer1.Selection.Visible = false;
                IsDirty = true;
                RenderInWindow();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void DuplicateObjectButton_Click(object sender, EventArgs e)
        {
            try
            {
                if (listBox1.SelectedItem != null)
                {
                    AddPdfShapeWrapper((listBox1.SelectedItem as ICloneable).Clone() as BaseWrapper);
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void SaveButton_Click(object sender, EventArgs e)
        {
            try
            {
                SaveDocument();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private DialogResult SaveDocument()
        {
            PdfGeneratedDocument doc = RenderDocument();
            SaveFileDialog save = new SaveFileDialog();
            save.FileName = LastFileName;
            save.Filter = "PDF Template Page|*.pdf";
            DialogResult res = save.ShowDialog();
            if (res == DialogResult.OK)
            {
                doc.Save(save.FileName);
                LastFileName = save.FileName;
                IsDirty = false;
            }
            return res;
        }

        private void OpenButton_Click(object sender, EventArgs e)
        {
            try
            {
                OpenDocument();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void OpenDocument()
        {
            if (IsDirty)
            {
                DialogResult res = AskToSave("before opening another template");
                if (res == DialogResult.Yes)
                {
                    if (SaveDocument() != DialogResult.OK)
                    {
                        return;
                    }
                }
                else if (res == DialogResult.Cancel)
                {
                    return;
                }
            }

            OpenFileDialog open = new OpenFileDialog();
            open.Filter = "PDF Template Page|*.pdf|All files|*.*";
            if (open.ShowDialog() == DialogResult.OK)
            {
                ClearDocument();

                using (Stream st = open.OpenFile())
                {
                    PdfGeneratedDocument doc = new PdfGeneratedDocument(null, null, st);
                    foreach (IPdfRenderable renderable in (doc.Pages[0] as PdfGeneratedPage).DrawingList)
                    {
                        listBox1.Items.Insert(0, RevertToDataObj(renderable));
                    }
                    if (listBox1.Items.Count > 0)
                    {
                        listBox1.SelectedIndex = 0;
                    }

                    _savedResources = doc.Resources;
                }
                LastFileName = open.FileName;
                RenderInWindow();
            }
        }

        private void ClearDocument()
        {
            IsDirty = false;
            listBox1.Items.Clear();
            propertyGrid1.SelectedObject = null;
            imageViewer1.Selection.Visible = false;
        }

        private void UpButton_Click(object sender, EventArgs e)
        {
            try
            {
                if (listBox1.SelectedItem == null) return;

                int index = listBox1.SelectedIndex;
                if (index == 0) return;
                object o = listBox1.SelectedItem;
                listBox1.Items.Remove(o);
                listBox1.Items.Insert(--index, o);
                listBox1.SelectedIndex = index;
                IsDirty = true;
                RenderInWindow();                
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void DownButton_Click(object sender, EventArgs e)
        {
            try
            {
                if (listBox1.SelectedItem == null) return;

                int index = listBox1.SelectedIndex;
                if (index == listBox1.Items.Count - 1) return;
                object o = listBox1.SelectedItem;
                listBox1.Items.Remove(o);
                listBox1.Items.Insert(++index, o);
                listBox1.SelectedIndex = index;
                IsDirty = true;
                RenderInWindow();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void AddImageButton_Click(object sender, EventArgs e)
        {
            try
            {
                OpenFileDialog open = new OpenFileDialog();
                DialogResult result = open.ShowDialog();
                if (result == DialogResult.OK)
                {
                    PdfImageWrapper wrap = new PdfImageWrapper(open.FileName);
                    SetNewObjectPosition(wrap);
                    AddPdfShapeWrapper(wrap);
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void ToCodeButton_Click(object sender, EventArgs e)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("PdfGeneratedDocument doc = new PdfGeneratedDocument();");
                sb.AppendLine("PdfGeneratedPage page = PdfDefaultPages.Letter;");
                sb.AppendLine("doc.Pages.Add(page);");
                foreach (BaseWrapper w in listBox1.Items)
                {
                    w.ToCode(sb);
                }
                sb.AppendLine("doc.Save(\"Template.pdf\");");
                Clipboard.SetText(sb.ToString());
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void RenderButton_Click(object sender, EventArgs e)
        {
            try
            {
                RenderInWindow();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }
#endregion

        private void listBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                propertyGrid1.SelectedObject = listBox1.SelectedItem;
                if (listBox1.SelectedItem == null) return;

                BaseWrapper sel = listBox1.SelectedItem as BaseWrapper;
                imageViewer1.Selection = new RectangleSelection(imageViewer1);
                Point tleft = Utils.InvertPoint(new Point(sel.ClickBounds.Location.X, sel.ClickBounds.Location.Y + sel.ClickBounds.Height));
                imageViewer1.Selection.Bounds = new Rectangle(tleft.X, tleft.Y, sel.ClickBounds.Width, sel.ClickBounds.Height);
                imageViewer1.Selection.Active = true;
                imageViewer1.Selection.Visible = true;
                imageViewer1.Selection.Changed += new RubberbandEventHandler(Selection_Changed);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        void Selection_Changed(object sender, RubberbandEventArgs e)
        {
            try
            {
                Rectangle newBounds = e.GetBounds();
                BaseWrapper wrap = listBox1.SelectedItem as BaseWrapper;
                SetBounds(newBounds, wrap);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void imageViewer1_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                // By default, the location returned to you by the mouse event is the location within the scrollable area
                Point properPoint = new Point(e.Location.X - imageViewer1.ScrollPosition.X, e.Location.Y - imageViewer1.ScrollPosition.Y);

                if (imageViewer1.Selection.Bounds.Contains(properPoint))
                    return;

                SelectObjectUnderneathPoint(properPoint);

                if (listBox1.SelectedItem == null)
                {
                    imageViewer1.Selection.Active = false;
                    imageViewer1.Selection.Visible = false;
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void propertyGrid1_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            try
            {
                IsDirty = true;
                RenderInWindow();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void SetBounds(Rectangle newBounds, BaseWrapper wrap)
        {
            if (wrap == null) return;
            if (wrap is PdfTextBoxWrapper)
            {
                var w = wrap as PdfTextBoxWrapper;
                var invert = Utils.InvertPoint(newBounds.Location);
                w.Bottom = invert.Y - newBounds.Height;
                w.Left = invert.X;
                w.Height = newBounds.Height;
                w.Width = newBounds.Width;
                RenderInWindow();
            }
            if (wrap is PdfRectangleWrapper)
            {
                var w = wrap as PdfRectangleWrapper;
                var invert = Utils.InvertPoint(newBounds.Location);
                w.Bottom = invert.Y-newBounds.Height;
                w.Left = invert.X;
                w.Height = newBounds.Height;
                w.Width = newBounds.Width;
                RenderInWindow();
            }
            if (wrap is PdfTextLineWrapper)
            {
                var w = wrap as PdfTextLineWrapper;
                var invert = Utils.InvertPoint(newBounds.Location);
                wrap.Left = invert.X;
                wrap.Bottom = invert.Y - w.Font.Size;
                RenderInWindow();
            }
            if (wrap is PdfImageWrapper)
            {
                var w = wrap as PdfImageWrapper;
                var invert = Utils.InvertPoint(newBounds.Location);
                w.Bottom = invert.Y - newBounds.Height;
                w.Left = invert.X;
                w.Height = newBounds.Height;
                w.Width = newBounds.Width;
                RenderInWindow();
            }
            if (wrap is WrappedShape)
            {
                //Maybe put it back on the selected object;
            }
        }

        private void RenderInWindow()
        {
            PdfGeneratedDocument doc = RenderDocument();
            UpdateListBox();
            MemoryStream m = new MemoryStream();
            doc.Save(m);
            m.Position = 0;
            AtalaImage img = new AtalaImage(m);
            imageViewer1.Image = img;
        }

        // Due to listbox limitation, the only way to 'refresh' one seems to be
        // to read all of its contents.
        private void UpdateListBox()
        {
            List<object> itemList = new List<object>();
            int selectedIndex = listBox1.SelectedIndex;

            foreach (object item in listBox1.Items)
            {
                itemList.Add(item);
            }

            listBox1.Items.Clear();

            foreach (object item in itemList)
            {
                listBox1.Items.Add(item);
            }

            listBox1.SelectedIndex = selectedIndex;
        }

        private PdfGeneratedDocument RenderDocument()
        {
            PdfGeneratedDocument doc = new PdfGeneratedDocument();
            if (_savedResources != null)
                doc.Resources = _savedResources;
            PdfGeneratedPage page = PdfDefaultPages.Letter;
            for (int i = listBox1.Items.Count - 1; i >= 0; i--)
            {
                BaseWrapper wrap = listBox1.Items[i] as BaseWrapper;
                if (wrap == null) throw new Exception("Invalid Pdf Object");

                PdfResourceWrapper pdfResource = wrap as PdfResourceWrapper;
                if (pdfResource != null)
                {
                    if (pdfResource.Type == PdfResourceType.Font)
                    {
                        if (!doc.Resources.Fonts.Contains(pdfResource.Font.Name))
                        {
                            string resourceName = doc.Resources.Fonts.AddFromFontName(pdfResource.Font.Name);
                            doc.Resources.Fonts.Add(pdfResource.Font.Name, doc.Resources.Fonts[resourceName]);
                            doc.Resources.Fonts.Remove(resourceName);
                        }
                        pdfResource.SetResourceName(pdfResource.Font.Name);
                    }
                    if (pdfResource.Type == PdfResourceType.Image)
                    {
                        if (pdfResource.Image != null)
                        {
                            string resourceName = doc.Resources.Images.AddImage(pdfResource.Image);
                            pdfResource.SetResourceName(resourceName);
                        }
                    }
                }

                page.DrawingList.Add(wrap.ToDisplayList());
            }
            doc.Pages.Add(page);
            return doc;
        }

        private object RevertToDataObj(IPdfRenderable renderable)
        {
            if (renderable is PdfTextBox)
                return new PdfTextBoxWrapper(renderable as PdfTextBox);
            if (renderable is PdfTextLine)
                return new PdfTextLineWrapper(renderable as PdfTextLine);
            if (renderable is PdfRectangle)
                return new PdfRectangleWrapper(renderable as PdfRectangle);
            if (renderable is PdfImageShape)
                return new PdfImageWrapper(renderable as PdfImageShape);
            return new WrappedShape(renderable);
            throw new Exception("Unknown Object in Template");
        }

        private void SelectObjectUnderneathPoint(Point p)
        {
            BaseWrapper clickedItem = null;

            foreach (BaseWrapper item in listBox1.Items)
            {
                if (item.ClickBounds.Contains(Utils.InvertPoint(p)))
                {
                    clickedItem = item;
                    break;
                }
            }
            listBox1.SelectedItem = clickedItem;
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        
        private void ShowHelp()
        {
            System.Diagnostics.Process.Start("http://www.atalasoft.com/products/dotpdf/template-generator");
        }

        private DialogResult AskToSave(string promptWhy)
        {
            return MessageBox.Show("Do you want to save changes " + promptWhy + "?", "DotPdf Template Page Generator", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                if (IsDirty)
                {
                    DialogResult res = AskToSave("before exiting");
                    if (res == DialogResult.OK)
                    {
                        if (SaveDocument() != DialogResult.OK)
                        {
                            e.Cancel = true;
                        }
                    }
                    else if (res == DialogResult.Cancel)
                    {
                        e.Cancel = true;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
                e.Cancel = true;
            }
        }

        private void Help_Click(object sender, EventArgs e)
        {
            try
            {
                ShowHelp();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

    }
}
