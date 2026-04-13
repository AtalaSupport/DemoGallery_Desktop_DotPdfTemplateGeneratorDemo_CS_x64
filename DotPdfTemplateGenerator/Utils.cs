using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Drawing;
using Atalasoft.PdfDoc.Generating;
using Atalasoft.PdfDoc.Geometry;

namespace DotPdfTemplateGenerator
{
        public class Utils
        {
            public static int resourceCounter = 0;

            internal static Color? ToColor(IPdfColor iPdfColor)
            {
                if (iPdfColor is IPdfRgbColor)
                {
                    IPdfRgbColor c = iPdfColor as IPdfRgbColor;
                    return new Color?(Color.FromArgb(255, (int)Math.Floor(c.R * 255), (int)Math.Floor(c.B * 255), (int)Math.Floor(c.G * 255)));
                }
                return null;
            }

            internal static void ToColorCode(Color? color, StringBuilder sb)
            {
                if (color.HasValue)
                {
                    sb.Append(String.Format("PdfColorFactory.FromColor(Color.FromArgb({0},{1},{2}))", (int)(color.Value.R * 255), (int)(color.Value.G * 255), (int)(color.Value.B * 255)));
                }
                else
                    sb.Append("null");
            }

            internal static PointF ToPointF(PdfPoint pdfPoint)
            {
                return new PointF((float)pdfPoint.X, (float)pdfPoint.Y);
            }

            internal static Font ToFont(string name, double size)
            {
                return new Font(name, (float)size);
            }

            // In PDF Space, the origin starts at the lower left corner. 
            // In Viewer space, the origin starts at the upper left corner.
            // This method converts a point between the two spaces.
            internal static Point InvertPoint(Point p)
            {
                return new Point(p.X, (int)(PdfDefaultPages.Letter.MediaBox.Height - p.Y));
            }

            internal static double CenterNewObjectBottom(int scrollPosition, int viewerHeight)
            {
                Point p = Utils.InvertPoint(new Point(0, viewerHeight / 2 - scrollPosition));
                return p.Y;
            }

            internal static double CenterNewObjectLeft(int scrollPosition, int viewerHeight)
            {
                return viewerHeight / 2 - scrollPosition;
            }
        }
}
