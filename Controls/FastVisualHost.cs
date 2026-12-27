using System.Windows;
using System.Windows.Media;

namespace MerchantBillingApp
{
     public class FastVisualHost : FrameworkElement
    { 
        private readonly VisualCollection _children;

        public FastVisualHost()
        {
            _children = new VisualCollection(this);
            
            // Create and add the low-level visual to the Visual Tree
            _children.Add(CreateVectorShape());
        }
        private DrawingVisual CreateVectorShape()
        {
            DrawingVisual drawingVisual = new DrawingVisual();

            // Open a DrawingContext to record vector instructions (Retained Mode)
            using (DrawingContext dc = drawingVisual.RenderOpen())
            {
                // Draw a crisp, hardware-accelerated circle using DIPs
                Brush fillBrush = new SolidColorBrush(Colors.CornflowerBlue);
                Pen borderPen = new Pen(Brushes.MidnightBlue, 3);
                
                dc.DrawEllipse(fillBrush, borderPen, new Point(200, 130), 80, 80);

                // Draw a rectangle inside the same visual node
                dc.DrawRectangle(Brushes.White, null, new Rect(160, 115, 80, 30));
            } // Closing the context sends the serialized instructions to the render thread

            return drawingVisual;
        }
         // Override these two members so the WPF layout & render engines know our visual exists
        protected override int VisualChildrenCount => _children.Count;

        protected override Visual GetVisualChild(int index) => _children[index];
    }
}
