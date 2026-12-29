using System.Drawing;
using LaserGRBL.GrblEmulator;
using Xunit;

namespace LaserGRBL.Tests.GrblEmulator
{
    public class GrayscaleJobResultTests
    {
        [Fact]
        public void RenderUsesLaserPowerAsGrayscale()
        {
            GrayscaleJobResult result = new GrayscaleJobResult();
            result.AddPath(new[]
            {
                new PointF(10, 10),
                new PointF(20, 10)
            }, 128);

            using (Bitmap image = result.Render())
            {
                Color pixel = image.GetPixel(600, 462);

                Assert.InRange(pixel.R, 120, 135);
                Assert.Equal(pixel.R, pixel.G);
                Assert.Equal(pixel.G, pixel.B);
                Assert.Equal(Color.White.ToArgb(), image.GetPixel(10, 10).ToArgb());
            }
        }

        [Fact]
        public void ClearRemovesCapturedMoves()
        {
            GrayscaleJobResult result = new GrayscaleJobResult();
            result.AddPath(new[]
            {
                new PointF(0, 0),
                new PointF(10, 10)
            }, 255);

            result.Clear();

            Assert.Equal(0, result.SegmentCount);
            using (Bitmap image = result.Render())
                Assert.Equal(Color.White.ToArgb(), image.GetPixel(600, 450).ToArgb());
        }

    }
}
