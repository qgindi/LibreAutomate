using System.Windows.Controls;
using Au.Controls;
using static Au.Controls.Sci;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace LA;

class PanelOutput {
	readonly KPanels.ILeaf _leaf;
	Grid _grid;
	readonly KWrapListBox _lb;
	readonly List<Channel> _channels = [];
	readonly _History _history = new();
	readonly Dictionary<string, string> _icons = [];
	
	public PanelOutput() {
		P.UiaSetName("Output panel");
		
		App.Commands.BindKeysTarget(P, "Output");
		_leaf = Panels.PanelManager["Output"];
		
		_grid = new();
		_grid.AddColumns(0, -1);
		_grid.AddRows(-1);
		P.Content = _grid;
		
		_lb = new() {
			Background = SystemColors.ControlBrush,
			SelectedItemBackground = SystemColors.WindowBrush,
			BorderThickness = new(0, 0, 1, 0)
		};
		_lb.UiaSetName("Output_channels");
		_lb.SelectionChanged += _lb_SelectionChanged;
		_grid.AddChild(_lb, 0, 0);
		
		var ch = new Channel(this, "Default", true, "Default channel") { Icon = "*Lucide.Logs" + EdIcons.black };
		_lb.SelectedIndex = 0;
	}
	
	public UserControl P { get; } = new();
	
	public Channel Default => _channels[0];
	
	public Channel Current { get; private set; }
	
	void _lb_SelectionChanged(object sender, SelectionChangedEventArgs e) {
		int i = _lb.SelectedIndex;
		Current?.Visibility = Visibility.Hidden;
		if (i < 0) {
			Current = null;
		} else {
			Current = _channels[i];
			_IndicatorHide(Current);
			Current.Visibility = Visibility.Visible;
		}
		App.Commands[nameof(Menus.Tools.Output.Output_close_channel)].Enable(i > 0);
	}
	
	public Channel FindChannel(string name) {
		if (name.NE()) return _channels[0];
		foreach (var v in _channels) {
			if (v.Name == name) return v; //case-sensitive
		}
		return null;
	}
	
	public Channel FindOrAddChannel(string name) => FindChannel(name) ?? new(this, name);
	
	public void ToggleWrapLines() {
		App.Settings.output_wrap ^= true;
		foreach (var v in _channels) v.SetWrapAndWhitespace_();
	}
	
	public void ToggleWhiteSpace() {
		App.Settings.output_white ^= true;
		foreach (var v in _channels) v.SetWrapAndWhitespace_();
	}
	
	public void ApplyNewStyles() {
		foreach (var v in _channels) v.SetStyles_();
	}
	
	public void CloseChannel() { _CloseChannel(Current); }
	
	void _CloseChannel(Channel c) {
		if (c.IsDefault) return;
		_lb.SelectedIndex = 0;
		_grid.Children.Remove(c);
		_lb.Items.Remove(c.li_);
		_channels.Remove(c);
		if (c.Icon != null) _icons[c.Name] = c.Icon;
		c.Dispose();
	}
	
	Dictionary<string, string> _resurrectIcon = [];
	
	public class Channel : KScintilla {
		readonly PanelOutput _p;
		readonly internal ListBoxItem li_;
		
		internal Channel(PanelOutput panel, string name, bool isDefault = false, string tooltip = null) {
			_p = panel;
			base.Name = "Output_channel";
			this.Name = name;
			IsDefault = isDefault;
			Visibility = Visibility.Hidden;
			
			AaInitReadOnlyAlways = true;
			AaInitTagsStyle = TagsStyle.AutoWithPrefix;
			AaInitImages = true;
			AaNoMouseSetFocus = MButtons.Middle;
			
			li_ = new() { ToolTip = tooltip ?? name, Content = Name, MinWidth = 25, MaxWidth = 45 };
			li_.UiaSetName("Channel - " + name);
			
			if (!isDefault) {
				if (_p._icons.Remove(name, out var icon)) Icon = icon;
				li_.MouseDown += (_, e) => { if (e.ChangedButton == System.Windows.Input.MouseButton.Middle) _p._CloseChannel(this); };
			}
			
			_p._lb.Items.Add(li_);
			_p._grid.AddChild(this, 0, 1);
			_p._channels.Add(this);
		}
		
		/// <summary>
		/// The channel name.
		/// Note: this is not the WPF element's `Name` property.
		/// </summary>
		public new string Name { get; private set; }
		
		public bool IsDefault { get; }
		
		public void Select() {
			if (this == _p.Current) return;
			_p._lb.SelectedItem = li_;
		}
		
		protected override void AaOnHandleCreated() {
			aaaMarginSetWidth(1, 3);
			SetStyles_();
			SetWrapAndWhitespace_();
			AaTags.CodeStylesProvider = CiUtil.GetScintillaStylingBytes8;
			
			if (IsDefault) {
				App.PrintServer.SetNotifications(AaWnd, Api.WM_APP);
				
				SciTags.AddCommonLinkTag("open", _OpenLink);
				SciTags.AddCommonLinkTag("script", _RunScript);
				SciTags.AddCommonLinkTag("google", _Google);
				SciTags.AddCommonLinkTag("+recipe", PanelHelp.OpenRecipe);
				SciTags.AddCommonLinkTag("+nuget", DNuget.ShowSingle);
				SciTags.AddCommonLinkTag("+options", s => { DOptions.AaShow(s.NE() ? null : Enum.Parse<DOptions.EPage>(s)); });
				SciTags.AddCommonLinkTag("+DProperties", static fid => {
					if (App.Model.FindCodeFile(fid) is { } f && App.Model.SetCurrentFile(f)) DProperties.ShowFor(f);
				});
				SciTags.AddCommonLinkTag("+DCustomize", DCustomize.ShowSingle);
			}
			
			base.AaOnHandleCreated();
			
			ProcessMessages_();
		}
		
		internal void SetStyles_() {
			var t = SciTheme.Default with {
				FontName = App.Settings.font_output.name,
				FontSize = App.Settings.font_output.size,
				Background = 0xF7F7F7,
			};
			t.ToScintilla(this);
			Call(SCI_SETWHITESPACESIZE, 2); //not DPI-scaled
		}
		
		internal void SetWrapAndWhitespace_() {
			Call(SCI_SETWRAPMODE, App.Settings.output_wrap ? SC_WRAP_WORD : 0);
			Call(SCI_SETVIEWWS, App.Settings.output_white);
			if (IsDefault) {
				App.Commands[nameof(Menus.Tools.Output.Output_wrap_lines)].Checked = App.Settings.output_wrap;
				App.Commands[nameof(Menus.Tools.Output.Output_white_space)].Checked = App.Settings.output_white;
			}
		}
		
		public string Icon {
			get => field;
			set {
				if (value == field) return;
				field = value;
				if (!value.NE()) {
					try { li_.Content = ImageUtil.LoadWpfImageElement(value); return; }
					catch { }
				}
				li_.Content = Name;
			}
		}
		
		public void Clear() { aaaClearText(); Call(SCI_SETSCROLLWIDTH, 1); }
		
		public void Copy() { Call(SCI_COPY); }
		
		protected override IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) {
			//WndUtil.PrintMsg(out var s, default, msg, wParam, lParam); print.qm2.write(s);
			switch (msg) {
			case Api.WM_APP:
				if (IsDefault) _p._ProcessMessages();
				return default;
			case Api.WM_MBUTTONDOWN:
				Clear();
				return default;
			case Api.WM_CONTEXTMENU:
				var m = new ContextMenu { PlacementTarget = this };
				App.Commands[nameof(Menus.Tools.Output)].CopyToMenu(m);
				m.IsOpen = true;
				return default;
			}
			return base.WndProc(hwnd, msg, wParam, lParam, ref handled);
		}
		
		internal readonly List<PrintServerMessage> messages_ = [];
		internal long lastTimeShouldBeVisible_;
		internal bool hasIndicator_;
		
		internal void ProcessMessages_() {
			if (messages_.Count == 0 || AaWnd.Is0) return;
			try {
				AaTags.PrintServerProcessMessages(messages_);
			}
			finally { messages_.Clear(); }
		}
	}
	
	void _ProcessMessages() {
		bool haveMessagesOrShow = false;
		Channel selectChannel = null;
		long time = Environment.TickCount64;
		string debugging = Panels.Debug.DebuggingFile?.DisplayName;
		
		while (App.PrintServer.GetMessage(out var m)) {
			if (m.Type == PrintServerMessageType.TaskEvent) {
				RecentTT.TriggerEvent(m);
				continue;
			}
			
			//if debugging, let's write to the debugger's channel, to avoid switching channels
			string channelName = m.Channel;
			if (debugging != null && channelName != PanelDebug.print.Name && m.Type == PrintServerMessageType.Write && m.Caller == debugging) {
				channelName = PanelDebug.print.Name;
			}
			
			var channel = FindChannel(channelName);
			if (channel == null) {
				if (m.Type is PrintServerMessageType.ChannelIcon) _icons[channelName] = m.Text;
				if (!(m.Type is PrintServerMessageType.Write or PrintServerMessageType.ChannelShow)) continue;
				channel = new(this, channelName);
			}
			
			switch (m.Type) {
			case PrintServerMessageType.Write:
				_PreprocessTextMessage(m);
				_history.Add(m);
				if (!m.Quiet) { selectChannel = channel; channel.lastTimeShouldBeVisible_ = time; }
				break;
			case PrintServerMessageType.Clear:
				if (channel != Current) _IndicatorHide(channel);
				break;
			case PrintServerMessageType.ChannelShow:
				selectChannel = channel;
				channel.lastTimeShouldBeVisible_ = time;
				haveMessagesOrShow = true;
				continue;
			case PrintServerMessageType.ChannelIcon:
				channel.Icon = m.Text;
				continue;
			}
			
			channel.messages_.Add(m);
			haveMessagesOrShow = true;
		}
		if (!haveMessagesOrShow) return;
		
		foreach (var v in _channels) {
			v.ProcessMessages_();
		}
		
		if (selectChannel != null) {
			selectChannel.Select();
			
			foreach (var v in _channels) {
				if (v != selectChannel) _IndicatorShow(v, time);
			}
			
			if (!P.IsVisible) _leaf.Visible = true;
		}
	}
	
	void _IndicatorShow(Channel channel, long time) {
		if (time - channel.lastTimeShouldBeVisible_ < 2000) { //rejected: if older, detect input idle...
			if (!channel.hasIndicator_) {
				channel.hasIndicator_ = true;
				channel.li_.SetValue(Control.BorderBrushProperty, s_indicatorBrush);
			}
		}
	}
	static Brush s_indicatorBrush = Brushes.LightGreen; //border left
	
	void _IndicatorHide(Channel channel) {
		if (channel.hasIndicator_) {
			channel.hasIndicator_ = false;
			if (channel != Current) channel.li_.ClearValue(Control.BorderBrushProperty);
			//else the control's OnSelectionChanged replaces the brush
		}
	}
	
	void _PreprocessTextMessage(PrintServerMessage m) {
		//create links in compilation errors/warnings or run-time stack trace
		var s = m.Text; int i;
		if (s.Length >= 22) {
			if (s.Starts("<><lc #") && (s.Eq(13, ">Compilation: ") || s.Eq(13, ">Can't export "))) { //compilation. Or error in meta while exporting.
				s_rxCompError ??= new regexp(@"(?m)^\[(.+?)(\((\d+),(\d+)\))?\]: ((?:error|warning) [^:\r\n]+): (.+)$");
				m.Text = s_rxCompError.Replace(s, (in m, b) => {
					if (App.Model.FindByFilePath(m[1].Value) is { } f) {
						string ewColor = m[5].Chars[0] == 'e' ? "red" : "green";
						b.Append($"<open {f.IdStringWithWorkspace}|{m[3].Chars}|{m[4].Chars}>{f.Name}{m[2].Chars}<>: <c {ewColor}>{m[5].Chars}<>: <_>{m[6].Chars}</_>");
					} else {
						b.Append(m.Chars);
					}
				});
			} else if ((i = s.Find("   at ") + 1) >= 0 && s.Find(":line ", i) > 0) { //stack trace with source file info
				_ModifyStackTraces(m);
			}
		}
	}
	static regexp s_rxCompError;
	
	static void _OpenLink(string s) {
		var a = s.Split('|');
		if (a.Length > 3) App.Model.OpenAndGoTo3(a[0], a[3]);
		else App.Model.OpenAndGoTo2(a[0], a.Length > 1 ? a[1] : null, a.Length > 2 ? a[2] : null);
	}
	
	static void _RunScript(string s) {
		var a = s.Split('|');
		var f = App.Model.FindCodeFile(a[0]); if (f == null) return;
		CompileRun.CompileAndRun(true, f, a.Length == 1 ? null : a.RemoveAt(0));
	}
	
	static void _Google(string s) {
		var a = s.Split('|');
		string s1 = a[0], s2 = a.Length > 1 ? a[1] : null;
		run.itSafe(App.Settings.internetSearchUrl + System.Net.WebUtility.UrlEncode(s1) + s2);
	}
	
	void _ModifyStackTraces(PrintServerMessage psm) {
		string s = psm.Text;
		//print.qm2.write("`" + s + "`");
		var b = _sbST;
		b.Clear();
		bool wasFormatted = s.Starts("<>");
		RXGroup[] aLit = null;
		if (wasFormatted) (s_rxLiteral ??= new regexp(@"(?s)<([\a_])>.+?</\1>")).FindAllG(s, 0, out aLit);
		else b.Append("<><\a>");
		int appendFrom = 0;
		
		//for each stack trace
		s_rxStack ??= new regexp(@"(?m)(^   at .+(?:\R|\z))+(^ *--.*\R(?1)+)*");
		foreach (var g1 in s_rxStack.FindAllG(s, 0)) {
			int start = g1.Start, end = g1.End;
			if (s[end - 1] == '\n' && s[--end - 1] == '\r') end--;
			bool inLiteral = true;
			if (wasFormatted) {
				if (s[end - 1] == '>') //don't include eg `<\a><>` at the end of the last line
					if ((s_rxClosingTags ??= new regexp(@"(?:<(?:/.+?)?>)+$")).Match(s, 0, out RXGroup g2, s.LastIndexOf('\n', end - 1)..end)) end = g2.Start;
				inLiteral = aLit?.Any(o => o.Start < start && o.End > end) ?? false;
			}
			if (s.Find("<\a>", start..end) >= 0 || s.Find("</\a>", start..end) >= 0 || s.Find("<_>", start..end) >= 0 || s.Find("</_>", start..end) >= 0) continue;
			
			b.Append(s, appendFrom, start - appendFrom); appendFrom = end;
			
			if (App.IsAtHome) { //remove the annoying last `at LA.App.Main...` line
				var span = s.AsSpan(start, end - start).TrimEnd();
				int iLast = span.LastIndexOf('\n') + 1;
				if (span.Eq(iLast, "   at LA.App.Main(String[] args)")) end -= span.Length - iLast;
			}
			
			//for each line that has source file info
			bool modified = false;
			s_rxAtLine ??= new regexp(@"(?m)^   at (.+?\)) in ([^\r\n<]+):line (\d+)$");
			foreach (var m in s_rxAtLine.FindAllV(s, start..end)) {
				var f = App.Model?.FindByFilePath(m[2].Value); if (f == null) continue;
				if (inLiteral) b.Append("</\a>");
				var line = m[3].Chars;
				b.Append($"   at <open {f.IdStringWithWorkspace}|{line}>line {line}<> in <bc #FAFAD2>{f.Name}<>");
				if (inLiteral) b.Append("<\a>");
				bool isMain = f.IsScript && 0 != s.Eq(m[1].Start, false, "Program.<Main>$(String[] args)", "Program..ctor(String[] args)", "Script..ctor(String[] args)");
				if (!isMain) {
					var method = m[1].Chars;
					if (!inLiteral && method.Contains('<')) b.Append("<\a>, ").Append(method).Append("</\a>"); else b.Append(", ").Append(method);
				}
				b.AppendLine();
				modified = true;
			}
			
			if (modified) { //append `<fold>raw stack trace</fold>`
				if (b[b.Length - 1] != '\n') b.AppendLine();
				if (inLiteral) b.Append("</\a>");
				b.Append("   <fold><\a>   --- Raw stack trace ---\r\n").Append(s, start, end - start);
				if (b[b.Length - 1] != '\n') b.AppendLine();
				b.Append("</\a></fold>");
				if (inLiteral) b.Append("<\a>");
			} else { //append raw stack trace
				if (!inLiteral) b.Append("<\a>");
				b.Append(s, start, end - start);
				if (!inLiteral) b.Append("</\a>");
			}
		}
		if (appendFrom > 0) {
			b.Append(s, appendFrom, s.Length - appendFrom);
			if (!wasFormatted) b.Append("</\a>");
			//print.qm2.write("+" + b);
			psm.Text = b.ToString();
		}
		
		b.Clear();
		if (b.Capacity > 10_000) b.Capacity = 0;
	}
	
	readonly StringBuilder _sbST = new();
	static regexp s_rxStack, s_rxClosingTags, s_rxAtLine, s_rxLiteral;
	
	#region history
	
	class _History {
		QueueArray<object> _q = new(100);
		
		public void Add(PrintServerMessage m) {
			Debug.Assert(m.Type == PrintServerMessageType.Write);
			
			if (m.Text.Length > 10_000) return;
			
			if (_q.Count == 0) {
				_q.Enqueue(m);
				return;
			}
			
			//Avoid likely-nonimportant frequent messages wiping out likely-important non-frequent messages from the history.
			//Place frequent messages from the same channel/source in a list of limited length, and queue that list.
			ref var last = ref _q[^1];
			PrintServerMessage p = last switch { PrintServerMessage k => k, QueueArray<PrintServerMessage> k => k[^1], _ => null };
			if (m.Channel == p.Channel && m.Caller == p.Caller && m.TimeUtc - p.TimeUtc < 50_000_0) { //50 ms
				switch (last) {
				case QueueArray<PrintServerMessage> a:
					if (a.Count >= 32) a.Dequeue();
					a.Enqueue(m);
					break;
				case PrintServerMessage k:
					var g = new QueueArray<PrintServerMessage>();
					g.Enqueue(k);
					g.Enqueue(m);
					last = g;
					break;
				}
			} else {
				if (_q.Count >= 100) _q.Dequeue();
				_q.Enqueue(m);
			}
		}
		
		public List<PrintServerMessage> ToFlatReverseList() {
			if (_q.Count == 0) return [];
			List<PrintServerMessage> a = new(_q.Count * 2);
			for (int i = _q.Count; --i >= 0;) {
				var v = _q[i];
				switch (v) {
				case PrintServerMessage m:
					a.Add(m);
					break;
				case QueueArray<PrintServerMessage> m:
					for (int j = m.Count; --j >= 0;) a.Add(m[j]);
					break;
				}
			}
			return a;
		}
	}
	
	public void History() {
		var a = _history.ToFlatReverseList();
		if (a.Count == 0) return;
		
		var p = new KPopupListBox { PlacementTarget = P, Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
		var xaml = """
<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
    <StackPanel>
        <Border Background="YellowGreen"><TextBlock Text="{Binding TimeAndCallerString}"/></Border>
        <TextBlock Text="{Binding Text}"/>
    </StackPanel>
</DataTemplate>
""";
		p.Control.ItemTemplate = (DataTemplate)XamlReader.Parse(xaml);
		p.Control.HorizontalContentAlignment = HorizontalAlignment.Stretch;
		p.Control.ItemsSource = a;
		
		p.OK += o => {
			var m = o as PrintServerMessage;
			var c = FindOrAddChannel(m.Channel);
			c.messages_.Add(m);
			c.ProcessMessages_();
			c.Select();
		};
		
		P.Dispatcher.InvokeAsync(() => {
			p.IsOpen = true;
		});
	}
	
	#endregion
}
