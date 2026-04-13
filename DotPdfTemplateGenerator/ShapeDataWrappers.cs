using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Drawing;
using Atalasoft.PdfDoc.Generating.Rendering;
using Atalasoft.PdfDoc.Generating.Shapes;
using Atalasoft.PdfDoc.Generating;
using Atalasoft.PdfDoc.Geometry;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using Atalasoft.PdfDoc.Generating.ResourceHandling;
using DotPdfTemplateGenerator;

namespace DotPdfTemplateGenerator
{
    public abstract class BaseWrapper : ICloneable
    {
        public virtual string Name { get; set; }
        public virtual Rectangle ClickBounds { get; private set; }

        public virtual double Left { get; set; }
        public virtual double Bottom { get; set; }

        protected abstract BaseWrapper MakeCloneObject();
        public virtual object Clone()
        {            
            BaseWrapper wrap = MakeCloneObject();

            wrap.Name = Name;
            wrap.Bottom = Bottom;
            wrap.Left = Left;

            return wrap;
        }
        
        public IPdfRenderable ToDisplayList()
        {
            IPdfRenderable r = CreateDisplayList();
            r.Name = this.Name;
            return r;
        }
        protected abstract IPdfRenderable CreateDisplayList();
        public abstract void ToCode(StringBuilder sb);

        protected abstract String ToDisplayString();

        public override string ToString()
        {
            if (Name != null && Name != "")
            {
                return Name;
            }
            else return ToDisplayString();
        }
    }

    public abstract class PdfResourceWrapper: BaseWrapper
    {
        public Font Font { get; set; }
        public Image Image { get; protected set; }
        public PdfResourceType Type;

        protected string ResourceName { get; set; }

        public PdfResourceWrapper()
        {
            ResourceName = "";
        }

        public void SetResourceName(string fontName)
        {
            ResourceName = fontName;
        }

        public override object Clone()
        {
            PdfResourceWrapper wrapper = base.Clone() as PdfResourceWrapper;
            wrapper.Font = this.Font;
            wrapper.Image = this.Image;
            return wrapper;
        }
    }

    public enum PdfResourceType
    {
        Image,
        Font
    }

    public class PdfRectangleWrapper:BaseWrapper
    {
        public PdfRectangleWrapper()
        {
            Left = 0;
            Bottom = 0;
            Width = 100;
            Height = 100;
            FillColor = null;
            OutlineColor = Color.Black;
            LineWidth = 1.0;
        }

        public PdfRectangleWrapper(PdfRectangle rect)
        {
            Left = rect.Bounds.Left;
            Bottom = rect.Bounds.Bottom;
            Width = rect.Bounds.Width;
            Height = rect.Bounds.Height;
            FillColor = Utils.ToColor(rect.FillColor);
            OutlineColor = Utils.ToColor(rect.OutlineColor);
            LineWidth = rect.Style.Width;
            Name = rect.Name;
        }

        
        public double Width { get; set; }
        public double Height { get; set; }
        public Color? FillColor { get; set; }
        public Color? OutlineColor { get; set; }
        public double LineWidth { get; set; }

        protected override string ToDisplayString()
        {
            return String.Format("Rect ({0},{1},{2},{3}) Fill: {4} Outline: {5}", Left, Bottom, Width, Height, FillColor, OutlineColor); 
        }

        #region IWrapper Members

        protected override IPdfRenderable CreateDisplayList()
        {
            return new PdfRectangle(new PdfBounds(Left, Bottom, Width, Height), OutlineColor.HasValue? PdfColorFactory.FromColor(OutlineColor.Value): null, LineWidth, FillColor!=null ? PdfColorFactory.FromColor(FillColor.Value) : null);
        }

        protected override BaseWrapper MakeCloneObject()
        {
            PdfRectangleWrapper wrapper = new PdfRectangleWrapper();
            wrapper.Width = this.Width;
            wrapper.Height = this.Height;
            wrapper.FillColor = this.FillColor;
            wrapper.OutlineColor = this.OutlineColor;
            wrapper.LineWidth = this.LineWidth;
            return wrapper;
        }

        public override Rectangle ClickBounds
        {
            get { return new Rectangle((int)this.Left, (int)(this.Bottom), (int)this.Width, (int)this.Height); }
        }


        public override void ToCode(StringBuilder sb)
        {
            sb.Append(String.Format("PdfRectangle rect" + Utils.resourceCounter + " = new PdfRectangle(new PdfBounds({0},{1},{2},{3}),", Left, Bottom, Width, Height)); 
            Utils.ToColorCode(OutlineColor,sb);
            sb.Append(",");
            sb.Append(LineWidth);
            sb.Append(",");
            Utils.ToColorCode(FillColor,sb);
            sb.AppendLine(");");
            sb.AppendLine(String.Format("rect" + Utils.resourceCounter + ".Name = \"{0}\";", Name));
            sb.AppendLine("page.DrawingList.Add(rect" + Utils.resourceCounter++ + ");");
        }
        #endregion

    }

    public class PdfTextLineWrapper : PdfResourceWrapper
    {
        public string Text { get; set; }

        public PdfTextLineWrapper()
        {
            Type = PdfResourceType.Font;
            Text = "TextLine";
            Font = new Font("Verdana", 16);
        }

        public PdfTextLineWrapper(PdfTextLine line)
        {
            Type = PdfResourceType.Font;
            this.ResourceName = line.FontName;
            this.Text = line.Text;
            this.Name = line.Name;
            this.Left = line.Location.X;
            this.Bottom = line.Location.Y;
            this.Font = Utils.ToFont(line.FontName, line.FontSize);
        }

        protected override string ToDisplayString()
        {
            return String.Format("TextLine ({0}, {1}) {2} \"{3}\"", Bottom, Left, Font, Text);
        }

        #region IWrapper Members

        protected override IPdfRenderable CreateDisplayList()
        {
            return new PdfTextLine(this.ResourceName, Font.Size, Text, new PdfPoint(Left, Bottom));            
        }

        protected override BaseWrapper MakeCloneObject()
        {
            PdfTextLineWrapper wrapper = new PdfTextLineWrapper();
            wrapper.Text = this.Text;            
            wrapper.ResourceName = this.ResourceName;

            return wrapper;
        }

        public override Rectangle ClickBounds
        {
            get { return new Rectangle((int)Left, (int)(Bottom), 50, (int)Font.Size); }
        }

        public override void ToCode(StringBuilder sb)
        {
            sb.AppendLine("string resourceName"+Utils.resourceCounter +" = doc.Resources.Fonts.AddFromFontName(\"" + Font.Name + "\");");
            sb.AppendLine(string.Format("PdfTextLine line" + Utils.resourceCounter + " = new PdfTextLine(resourceName" + Utils.resourceCounter + ", {0}, \"{1}\", new PdfPoint({2}, {3}));", Font.Size, Text, Left, Bottom));
            sb.AppendLine(String.Format("line" + Utils.resourceCounter + ".Name = \"{0}\";", Name));
            sb.AppendLine("page.DrawingList.Add(line" + Utils.resourceCounter++ + ");");
        }
        #endregion
    }

    public class PdfTextBoxWrapper : PdfResourceWrapper
    {
        public double Width { get; set; }
        public double Height { get; set; }
        public Color? FillColor { get; set; }
        public Color? OutlineColor { get; set; }
        public string Text { get; set; }

        public PdfTextBoxWrapper()
        {
            Type = PdfResourceType.Font;
            Left = 0;
            Bottom = 0;
            Width = 100;
            Height = 100;
            FillColor = Color.Black;
            Font = new Font(FontFamily.GenericSansSerif, 16);
            Text = "TextBox";
        }

        public PdfTextBoxWrapper(PdfTextBox box)
        {
            Type = PdfResourceType.Font;
            Left = box.Bounds.Left;
            Bottom = box.Bounds.Bottom;
            Width = box.Bounds.Width;
            Height = box.Bounds.Height;
            FillColor = Utils.ToColor(box.FillColor);
            OutlineColor = Utils.ToColor(box.OutlineColor);
            Text = box.Text;
            Font = Utils.ToFont(box.FontName,box.FontSize);
        }

        protected override string ToDisplayString()
        {
            return String.Format("TextBox ({0},{1},{2},{3}) Fill: {4} Outline: {5}", Left, Bottom, Width, Height, FillColor.HasValue ? PdfColorFactory.FromColor(FillColor.Value) : null, OutlineColor.HasValue? PdfColorFactory.FromColor(OutlineColor.Value): null); 
        }

        #region IWrapper Members

        protected override IPdfRenderable CreateDisplayList()
        {
            PdfTextBox box = new PdfTextBox(new PdfBounds(Left, Bottom, Width, Height), ResourceName, Font.Size, OutlineColor.HasValue ? PdfColorFactory.FromColor(OutlineColor.Value) : null, 1.0, FillColor.HasValue ? PdfColorFactory.FromColor(FillColor.Value) : null);
            box.Text = Text;
            return box;
        }

        protected override BaseWrapper MakeCloneObject()
        {
            PdfTextBoxWrapper wrapper = new PdfTextBoxWrapper();
            wrapper.Text = this.Text;
            wrapper.ResourceName = this.ResourceName;
            wrapper.Width = this.Width;
            wrapper.Height = this.Height;
            wrapper.FillColor = this.FillColor;
            wrapper.OutlineColor = this.OutlineColor;
            
            return wrapper;
        }

        public override Rectangle ClickBounds
        {
	        get { return new Rectangle((int)this.Left, (int)(this.Bottom), (int)this.Width, (int)this.Height); }
        }

        public override void ToCode(StringBuilder sb)
        {
            sb.AppendLine("string resourceName" + Utils.resourceCounter + " = doc.Resources.Fonts.AddFromFontName(\"" + Font.Name + "\");");
            sb.Append(string.Format("PdfTextBox box" + Utils.resourceCounter + " = new PdfTextBox(new PdfBounds({0}, {1}, {2}, {3}), resourceName" + Utils.resourceCounter + ", {4}, ", Left, Bottom, Width, Height, Font.Size));
            Utils.ToColorCode(OutlineColor, sb);
            sb.Append(", " + 1.0 + ", ");
            Utils.ToColorCode(FillColor, sb);
            sb.AppendLine(");");
            sb.AppendLine("box" + Utils.resourceCounter + ".Text = \"" + Text + "\";");
            sb.AppendLine(String.Format("box" + Utils.resourceCounter + ".Name = \"{0}\";", Name));
            sb.AppendLine("page.DrawingList.Add(box" + Utils.resourceCounter++ + ");");
        }

        #endregion
    }

    public class WrappedShape : BaseWrapper
    {
        IPdfRenderable _rend;

        public WrappedShape(IPdfRenderable r)
        {
            _rend = r;
        }

        protected override string ToDisplayString()
        {
            return "Unknown Renderable Object";
        }

        #region IWrapper Members

        protected override IPdfRenderable CreateDisplayList()
        {
            return _rend;
        }

        protected override BaseWrapper MakeCloneObject()
        {
            throw new Exception("Unknown objects cannot be duplicated.");
        }

        public override Rectangle ClickBounds
        {
	        get { return new Rectangle(0, 0, 0, 0); }
        }

        public override void ToCode(StringBuilder sb)
        {
            sb.Append("Cannot generate code for unknown object.");
        }

        #endregion
}

    public class PdfImageWrapper : PdfResourceWrapper
    {
        public PdfImageWrapper()
        {
        }

        public PdfImageWrapper(string path)
        {
            Type = PdfResourceType.Image;
            Image = new Bitmap(path);
            Width = Image.Width;
            Height = Image.Height;
        }

        public PdfImageWrapper(PdfImageShape shape)
        {
            ResourceName = shape.ImageName;
            Width = shape.Bounds.Width;
            Height = shape.Bounds.Height;
            Left = shape.Bounds.Left;
            Bottom = shape.Bounds.Bottom;
            Image = null;
            Type = PdfResourceType.Image;
            Name = shape.Name;
        }

        public double Height { get; set; }
        public double Width { get; set; }

        protected override string ToDisplayString()
        {
            return String.Format("Image ({0},{1},{2},{3})", Left, Bottom, Width, Height);
        }

        #region IWrapper Members 


        protected override IPdfRenderable CreateDisplayList()
        {
            PdfImageShape img = new PdfImageShape(ResourceName, new PdfBounds(Left, Bottom, Width, Height));
            return img;
        }

        protected override BaseWrapper MakeCloneObject()
        {
            PdfImageWrapper wrap = new PdfImageWrapper();
            wrap.ResourceName = ResourceName;
            wrap.Width = this.Width;
            wrap.Height = this.Height;
            wrap.Type = PdfResourceType.Image;
            
            return wrap;
        }

        public override Rectangle ClickBounds
        {
            get { return new Rectangle((int)Left, (int)Bottom, (int)Width, (int)Height); }
        }

        public override void ToCode(StringBuilder sb)
        {
            sb.AppendLine("string imageName" + Utils.resourceCounter + " = doc.Resources.Images.AddImage(new Bitmap(\\*INSERT PATH HERE*\\));");
            sb.AppendLine(string.Format("PdfImageShape img" + Utils.resourceCounter + " = new PdfImageShape(imageName" + Utils.resourceCounter + ", new PdfBounds({0}, {1}, {2}, {3}));", Left, Bottom, Width, Height));
            sb.AppendLine(String.Format("img" + Utils.resourceCounter + ".Name = \"{0}\";", Name));
            sb.AppendLine("page.DrawingList.Add(img" + Utils.resourceCounter + ");");
        }

        #endregion
}
}