//Copyright (c) 2016-2021 Diego Settimi - https://github.com/arkypita/

// This program is free software; you can redistribute it and/or modify  it under the terms of the GPLv3 General Public License as published by  the Free Software Foundation; either version 3 of the License, or (at  your option) any later version.
// This program is distributed in the hope that it will be useful, but  WITHOUT ANY WARRANTY; without even the implied warranty of  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GPLv3  General Public License for more details.
// You should have received a copy of the GPLv3 General Public License  along with this program; if not, write to the Free Software  Foundation, Inc., 59 Temple Place, Suite 330, Boston, MA 02111-1307,  USA. using System;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace LaserGRBL.GrblEmulator
{
	public partial class EmulatorUI : Form
	{
		private static EmulatorUI istance;
		private bool canclose = false;
		RollingBuffer rb = new RollingBuffer(30);
		private readonly object logLock = new object();
		private readonly GrayscaleJobResult grayscaleResult = new GrayscaleJobResult();
		private TabControl tabs;
		private PictureBox resultPicture;
		private Button renderResultButton;
		private Button saveResultButton;
		private Label resultStatus;
		private int renderedResultRevision = -1;
		private const int CP_NOCLOSE_BUTTON = 0x200;
		protected override CreateParams CreateParams
		{
			get
			{
				CreateParams myCp = base.CreateParams;
				myCp.ClassStyle = myCp.ClassStyle | CP_NOCLOSE_BUTTON;
				return myCp;
			}
		}

		public static void ShowUI(string initmessage)
		{
			if (istance == null)
			{
				istance = new EmulatorUI(initmessage);
				istance.Show();
			}
		}

		public static void HideUI()
		{
			if (istance != null)
			{
				istance.canclose = true;
				istance.Hide();
				istance.Dispose();
				istance = null;
			}
		}

		public EmulatorUI(string initmessage)
		{
			InitializeComponent();
			InitializeResultView();
			Grblv11Emulator.EmulatorMessage += Grblv11Emulator_EmulatorMessage;
			Grblv11Emulator_EmulatorMessage(initmessage);
		}

		private void InitializeResultView()
		{
			Controls.Remove(RTB);

			tabs = new TabControl { Dock = DockStyle.Fill };
			TabPage logPage = new TabPage("GRBL log");
			TabPage resultPage = new TabPage("Grayscale result");
			logPage.Controls.Add(RTB);
			RTB.Dock = DockStyle.Fill;

			resultPicture = new PictureBox
			{
				BackColor = Color.White,
				Dock = DockStyle.Fill,
				SizeMode = PictureBoxSizeMode.Zoom
			};

			Panel toolbar = new Panel { Dock = DockStyle.Bottom, Height = 42 };
			renderResultButton = new Button
			{
				Dock = DockStyle.Left,
				Text = "Update preview",
				Width = 120
			};
			renderResultButton.Click += RenderResultButton_Click;

			saveResultButton = new Button
			{
				Dock = DockStyle.Right,
				Text = "Save PNG",
				Width = 100,
				Enabled = false
			};
			saveResultButton.Click += SaveResultButton_Click;

			resultStatus = new Label
			{
				Dock = DockStyle.Fill,
				TextAlign = ContentAlignment.MiddleLeft,
				Text = "Approximate grayscale from received laser power (S)."
			};

			toolbar.Controls.Add(resultStatus);
			toolbar.Controls.Add(saveResultButton);
			toolbar.Controls.Add(renderResultButton);
			resultPage.Controls.Add(resultPicture);
			resultPage.Controls.Add(toolbar);
			tabs.TabPages.Add(logPage);
			tabs.TabPages.Add(resultPage);

			Controls.Add(tabs);
			ClientSize = new Size(900, 600);
			FormBorderStyle = FormBorderStyle.Sizable;
			MaximizeBox = true;
		}


		void Grblv11Emulator_EmulatorMessage(string message)
		{
			lock (logLock)
			{
				if (message == null)
				{
					rb.Clear();
					grayscaleResult.Clear();
				}
				else
				{
					rb.Add(message);
				}
			}
		}

		internal static void AddBurnPath(PointF[] points, byte intensity)
		{
			EmulatorUI ui = istance;
			if (ui != null)
				ui.grayscaleResult.AddPath(points, intensity);
		}

		private void RenderResultButton_Click(object sender, EventArgs e)
		{
			RenderResult();
		}

		private void SaveResultButton_Click(object sender, EventArgs e)
		{
			if (grayscaleResult.SegmentCount == 0)
				return;

			using (SaveFileDialog dialog = new SaveFileDialog
			{
				Filter = "PNG image (*.png)|*.png",
				DefaultExt = "png",
				AddExtension = true,
				FileName = "LaserGRBL-result.png"
			})
			{
				if (dialog.ShowDialog(this) != DialogResult.OK)
					return;

				Bitmap bitmap = grayscaleResult.Render();
				try
				{
					bitmap.Save(dialog.FileName, ImageFormat.Png);
				}
				catch (Exception ex)
				{
					bitmap.Dispose();
					MessageBox.Show(this, ex.Message, "Unable to save preview", MessageBoxButtons.OK, MessageBoxIcon.Error);
					return;
				}

				SetResultImage(bitmap);
				resultStatus.Text = "Saved grayscale preview. Appearance is an estimate, not a material simulation.";
			}
		}

		private void RenderResult()
		{
			int segmentCount = grayscaleResult.SegmentCount;
			if (segmentCount == 0)
			{
				resultStatus.Text = "No laser-on movement received yet.";
				return;
			}

			SetResultImage(grayscaleResult.Render());
			resultStatus.Text = string.Format(
				"{0:N0} laser-on moves; grayscale is estimated from S power, not material response.",
				segmentCount);
		}

		private void SetResultImage(Bitmap bitmap)
		{
			Image previous = resultPicture.Image;
			resultPicture.Image = bitmap;
			if (previous != null)
				previous.Dispose();

			renderedResultRevision = grayscaleResult.Revision;
		}

		private void RT_Tick(object sender, EventArgs e)
		{
			string buff = "";

			string[] arr;
			lock (logLock)
				arr = rb.ToArray();

			foreach (string s in arr)
				buff = buff + s + "\r\n";

			RTB.Text = buff;

				
			RTB.SelectionStart = RTB.TextLength;
			RTB.ScrollToCaret();

			int revision = grayscaleResult.Revision;
			int segmentCount = grayscaleResult.SegmentCount;
			renderResultButton.Enabled = segmentCount > 0;
			saveResultButton.Enabled = segmentCount > 0;
			if (revision != renderedResultRevision)
			{
				if (segmentCount == 0)
				{
					SetResultImage(null);
					resultStatus.Text = "No laser-on movement received yet.";
				}
				else
				{
					resultStatus.Text = string.Format(
						"{0:N0} laser-on moves received. Click Update preview when the job is done.",
						segmentCount);
				}
			}
		}

		private void EmulatorUI_FormClosing(object sender, FormClosingEventArgs e)
		{
			e.Cancel = !canclose;
		}
	}

	internal sealed class GrayscaleJobResult
	{
		private struct Segment
		{
			public float X1;
			public float Y1;
			public float X2;
			public float Y2;
			public byte Intensity;
		}

		private const int ImageWidth = 1200;
		private const int ImageHeight = 900;
		private const float Margin = 24;
		private const float SimulatedBeamWidth = 0.2f;
		private readonly object sync = new object();
		private readonly List<Segment> segments = new List<Segment>();
		private int revision;

		public int Revision
		{
			get { lock (sync) return revision; }
		}

		public int SegmentCount
		{
			get { lock (sync) return segments.Count; }
		}

		public void AddPath(PointF[] points, byte intensity)
		{
			if (points == null || points.Length < 2 || intensity == 0)
				return;

			lock (sync)
			{
				for (int i = 1; i < points.Length; i++)
				{
					PointF start = points[i - 1];
					PointF end = points[i];
					if (IsFinite(start.X) && IsFinite(start.Y) && IsFinite(end.X) && IsFinite(end.Y) &&
						(start.X != end.X || start.Y != end.Y))
					{
						segments.Add(new Segment
						{
							X1 = start.X,
							Y1 = start.Y,
							X2 = end.X,
							Y2 = end.Y,
							Intensity = intensity
						});
					}
				}

				revision++;
			}
		}

		public void Clear()
		{
			lock (sync)
			{
				segments.Clear();
				revision++;
			}
		}

		public Bitmap Render()
		{
			Segment[] snapshot;
			lock (sync)
				snapshot = segments.ToArray();

			Bitmap bitmap = new Bitmap(ImageWidth, ImageHeight);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.Clear(Color.White);
				graphics.SmoothingMode = SmoothingMode.AntiAlias;
				if (snapshot.Length == 0)
					return bitmap;

				float minX = float.MaxValue;
				float minY = float.MaxValue;
				float maxX = float.MinValue;
				float maxY = float.MinValue;
				foreach (Segment segment in snapshot)
				{
					minX = Math.Min(minX, Math.Min(segment.X1, segment.X2));
					minY = Math.Min(minY, Math.Min(segment.Y1, segment.Y2));
					maxX = Math.Max(maxX, Math.Max(segment.X1, segment.X2));
					maxY = Math.Max(maxY, Math.Max(segment.Y1, segment.Y2));
				}

				float rangeX = Math.Max(maxX - minX, SimulatedBeamWidth);
				float rangeY = Math.Max(maxY - minY, SimulatedBeamWidth);
				float scale = Math.Min(
					(ImageWidth - 2 * Margin) / rangeX,
					(ImageHeight - 2 * Margin) / rangeY);
				float offsetX = (ImageWidth - rangeX * scale) / 2;
				float offsetY = (ImageHeight - rangeY * scale) / 2;
				float lineWidth = Math.Max(1, SimulatedBeamWidth * scale);

				Pen[] pens = new Pen[256];
				try
				{
					foreach (Segment segment in snapshot)
					{
						Pen pen = pens[segment.Intensity];
						if (pen == null)
						{
							pen = new Pen(Color.FromArgb(segment.Intensity, 0, 0, 0), lineWidth)
							{
								StartCap = LineCap.Round,
								EndCap = LineCap.Round
							};
							pens[segment.Intensity] = pen;
						}

						graphics.DrawLine(
							pen,
							offsetX + (segment.X1 - minX) * scale,
							ImageHeight - offsetY - (segment.Y1 - minY) * scale,
							offsetX + (segment.X2 - minX) * scale,
							ImageHeight - offsetY - (segment.Y2 - minY) * scale);
					}
				}
				finally
				{
					foreach (Pen pen in pens)
						if (pen != null)
							pen.Dispose();
				}
			}

			return bitmap;
		}

		private static bool IsFinite(float value)
		{
			return !float.IsNaN(value) && !float.IsInfinity(value);
		}
	}


	public class RollingBuffer //one reader, one writer... no need to sync?!
	{
		private string[] buffer;
		private int head;
		private int tail;
		private int count;
		private int capacity;

		public RollingBuffer(int size)
		{
			lock(this)
			{ 
				buffer = new string[size];
				capacity = size;
				head = 0;
				tail = 0;
				count = 0;
			}
		}

		public void Add(string item)
		{
			//lock (this)
			//{ 
				buffer[head] = item;
				head = (head + 1) % capacity;

				if (count == capacity)
				{
					tail = (tail + 1) % capacity; // Overwrite oldest element
				}
				else
				{
					count++;
				}
			//}
		}

		public string[] ToArray()
		{
			//lock(this)
			//{ 
				string[] result = new string[count];
				for (int i = 0; i < count; i++)
						result[i] = buffer[(tail + i) % capacity];
				return result;
			//}
		}

		internal void Clear()
		{
			//lock (this)
			//{
				head = 0;
				tail = 0;
				count = 0;
			//}
		}

		public int Count
		{
			get { return count; }
		}

		public int Capacity
		{
			get { return capacity; }
		}
	}
}
