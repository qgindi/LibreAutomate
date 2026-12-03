/*
Single global server is supported in this user session.
Single local server is supported in this process.

Server does not implement an output window etc. It just collects messages and notifies an output window. Asynchronously.

How global output server/client is implemented:
	Single server and multiple clients.
	Server receives messages sent by clients.
	Clients - processes that send text messages to the server. The server's process also can be client.
	For IPC is used mailslot, waitable timer and shared memory (SM).
	Server:
		Creates mailslot and timer. Sets a bool about it in SM.
		Waits for timer and reads messages from mailslot.
			For better reliability, also checks mailslot periodically.
			If messages available, notifies an output window.
		On exit clears the bool in SM.
	Client, when sending a text message:
		If the SM bool is not set - discards the message, and closes mailslot if was open. Else:
		If not still done, opens mailslot.
		Writes message to mailslot.
		Sets timer if not set. Uses another bool in SM to indicate that the timer is set; server clears it.

How local output server/client is implemented:
	Similar to global. Differences:
	Single server and single client (the same process).
	Uses waitable timer, but not mailslot/SM. Instead of mailslot, adds messages directly to _messages. Instead of SM, uses static variables.

*/

namespace Au.More {
	/// <summary>
	/// Receives messages sent by <see cref="print.it"/>.
	/// </summary>
	/// <remarks>
	/// If server is global, clients can be multiple processes, including this. Else only this process.
	/// Works asynchronously, to make writing messages faster.
	/// When a client writes a message, the message arrives to the server with some delay and is placed in a queue.
	/// You then can get/remove messages from the queue (call <see cref="GetMessage"/>) and display them in a window (for example).
	/// You can be notified about new messages.
	/// 
	/// Recommended setup (see example):
	/// 1. When your application starts, create a <c>PrintServer</c> instance and assign to a static variable. Call <see cref="Start"/>.
	/// 2. When your application creates its output window, call <see cref="SetNotifications"/> to set window/message for notifications.
	/// 3. In window procedure, when received the notification message, get/remove/display all new output messages.
	/// 4. Call <see cref="Stop"/> when closing the window.
	/// </remarks>
	/// <example>
	/// Simple program with output window.
	/// <code><![CDATA[
	/// using System.Windows.Forms;
	/// 
	/// class OutputFormExample : Form {
	/// 	TextBox _tb;
	/// 
	/// 	public OutputFormExample()
	/// 	{
	/// 		_tb = new TextBox();
	/// 		_tb.ReadOnly = true;
	/// 		_tb.Multiline = true;
	/// 		_tb.ScrollBars = ScrollBars.Both;
	/// 		_tb.WordWrap = false;
	/// 		_tb.Dock = DockStyle.Fill;
	/// 		_tb.TabStop = false;
	/// 		this.Controls.Add(_tb);
	/// 	}
	/// 
	/// 	protected override void OnHandleCreated(EventArgs e) {
	/// 		_os.SetNotifications(this.Hwnd(), WM_APP);
	/// 		base.OnHandleCreated(e);
	/// 	}
	/// 
	/// 	protected override void WndProc(ref Message m) {
	/// 		if(m.Msg == WM_APP) _ProcessMessages();
	/// 		base.WndProc(ref m);
	/// 	}
	/// 	
	/// 	internal const int WM_APP = 0x8000;
	/// 
	/// 	void _ProcessMessages()
	/// 	{
	/// 		while(_os.GetMessage(out var m)) {
	/// 			switch(m.Type) {
	/// 			case PrintServerMessageType.Clear:
	/// 				_tb.Clear();
	/// 				break;
	/// 			case PrintServerMessageType.Write:
	/// 				//_tb.AppendText(m.Text);
	/// 				_tb.AppendText($"{DateTime.FromFileTimeUtc(m.TimeUtc).ToLocalTime()}  {m.Caller}  {m.Text}");
	/// 				break;
	/// 			}
	/// 		}
	/// 	}
	/// 
	/// 	static PrintServer _os = new(isGlobal: false);
	/// 
	/// 	[STAThread]
	/// 	static void Main()
	/// 	{
	/// 		_os.Start();
	/// 
	/// 		//test Write and Clear, before and after creating window
	/// 		print.ignoreConsole = true;
	/// 		print.it("test before setting notifications");
	/// 		Task.Run(() => { 1.s(); print.it("test after"); 1.s(); print.clear(); 1.s(); print.it("test after Clear"); });
	/// 
	/// 		Application.Run(new OutputFormExample());
	/// 		_os.Stop();
	/// 	}
	/// }
	/// ]]></code>
	/// </example>
	public unsafe class PrintServer {
		//info:
		//Although global and local servers are implemented quite differently, the interface is almost the same. For this and other reasons I decided to use single class.
		//For local server, the thread and kernel timer would be not necessary. Instead could use just a user timer. But it has some limitations etc.
		
		readonly ConcurrentQueue<PrintServerMessage> _messages = new(); //all received and still not removed messages that were sent by clients when they call print.it etc
		Handle_ _mailslot; //used if global
		WaitableTimer _timer; //used always
		wnd _notifWnd;
		int _notifMsg;
		bool _isStarted;
		readonly bool _isGlobal;
		bool _isLocalTimer;
		
		/// <param name="isGlobal">
		/// If <c>true</c>, will receive output from all processes that don't have local server.
		/// </param>
		public PrintServer(bool isGlobal) => _isGlobal = isGlobal;
		
		/// <summary>
		/// Starts server.
		/// </summary>
		/// <returns><c>false</c> if server already exists (if global - in any process).</returns>
		/// <exception cref="AuException">Failed.</exception>
		public bool Start() {
			lock (this) {
				if (print.s_localServer != null) return false;
				if (_isGlobal) {
					var m = Api.CreateMailslot(MailslotName_, 0, 0, Api.SECURITY_ATTRIBUTES.ForLowIL);
					if (m.Is0) {
						var e = lastError.code;
						if (e == Api.ERROR_ALREADY_EXISTS) return false; //called not first time, or exists in another process
						throw new AuException(e, "*create mailslot");
					}
					
					_mailslot = m;
					_CreateTimerAndThread();
					SM_->isServer = 1;
				} else {
					_CreateTimerAndThread();
				}
				
				print.s_localServer = this; //if global server, will work as local when writes same process
				_isStarted = true;
			}
			return true;
		}
		
		void _CreateTimerAndThread() {
			try {
				if (_isGlobal) _timer = WaitableTimer.Create(false, TimerName_);
				else _timer = WaitableTimer.Create();
				
				run.thread(_Thread, sta: false).Name = "Au.PrintServer";
			}
			catch {
				if (_isGlobal) _mailslot.Dispose();
				_timer?.Close(); _timer = null;
				throw;
			}
		}
		
		/// <summary>
		/// Stops server.
		/// </summary>
		public void Stop() {
			lock (this) {
				if (!_isStarted) return;
				_isStarted = false;
				if (_isGlobal) {
					_mailslot.Dispose();
					SM_->isServer = 0;
				}
				print.s_localServer = null;
				_timer?.Set(0); //break thread loop; use minimal time. //info: the thread will dispose _timer and set=null
			}
		}
		
		/// <summary>
		/// Calls <see cref="Stop"/>.
		/// </summary>
		~PrintServer() => Stop();
		
		/// <summary>
		/// Sets window/message to be notified about server events.
		/// </summary>
		/// <param name="w">Your window that displays output, or any other window. Its window procedure on <i>message</i> should call <see cref="GetMessage"/> until it returns <c>false</c>. See example in class help.</param>
		/// <param name="message">Windows message to send to <i>w</i> when one or more output events are available. For example <ms>WM_USER</ms> or <ms>WM_APP</ms>.</param>
		public void SetNotifications(wnd w, int message) {
			_notifMsg = message;
			_notifWnd = w;
			if (!w.Is0) _timer?.Set(30);
		}
		
		void _Thread() {
			try {
				for (int period = 1000; ;) {
					bool isTimerEvent = _timer.WaitOne(period); //true if timer event, false if timeout
					if (isTimerEvent) {
						if (_isGlobal) SM_->isTimer = 0;
						_isLocalTimer = false;
					}
					
					lock (this) {
						if (!_isStarted) {
							_timer.Dispose(); _timer = null;
							break;
						}
						
						if (_isGlobal) { //read messages from mailslot and add to _messages. Else messages are added directly to _messages.
							while (Api.GetMailslotInfo(_mailslot, null, out int nextSize, out var msgCount) && msgCount > 0) {
								//note: GetMailslotInfo makes Systeminformer show constant 24 B/s I/O total rate. Does not depend on period.
								_ReadMailslotMessage(nextSize);
								if (msgCount == 1) break;
							}
						}
					}
					
					if (!_notifWnd.Is0 && !_messages.IsEmpty) {
						if (!_notifWnd.IsAlive) break;
						_notifWnd.Send(_notifMsg);
					}
					
					if (isTimerEvent) period = 50; //check after 50 ms, to avoid 1000 ms delay in case a client did not set timer because SM_->isTimer was still 1 although the timer was already signaled
					else period = 1000; //check every 1000 ms, for full reliability
				}
			}
			catch (Exception ex) {
				Debug_.Dialog(ex);
			}
		}
		
		[SkipLocalsInit]
		void _ReadMailslotMessage(int size) {
			using FastBuffer<byte> b = new(size + 4); //+4 for "\r\n"
			var p = b.p;
			bool ok = Api.ReadFile(_mailslot, p, size, out var readSize) && readSize == size;
			if (ok && b.TryRead(out byte t)) {
				PrintChannel channel = default;
				if (0 != (t & 128)) { //has channel
					if (!b.TryRead(out string channelName)) return;
					channel = new(channelName, 0 != (t & 1));
					if (!b.TryRead(out t)) return;
				}
				
				var mtype = (PrintServerMessageType)t;
				long time = 0;
				string text = null, text2 = null;
				bool readText = false;
				
				switch (mtype) {
				case PrintServerMessageType.Write or PrintServerMessageType.TaskEvent:
					ok = false;
					if (!b.TryRead(out time)) break;
					if (!b.TryRead(out byte lenCaller)) break;
					if (lenCaller > 0 && !b.TryRead(lenCaller, out text2)) break;
					bool appendRN = !NoNewline && mtype == PrintServerMessageType.Write;
					int len = (size - b.Position) / 2;
					if (len > 0) {
						if (appendRN) {
							char* r = (char*)(b.p + size);
							r[0] = '\r'; r[1] = '\n';
							len += 2;
						}
						if (!b.TryRead(len, out text)) break;
					} else {
						text = appendRN ? "\r\n" : "";
					}
					ok = true;
					break;
				case PrintServerMessageType.ScrollTo:
					ok = b.TryRead(out text2);
					break;
				case PrintServerMessageType.Replace:
					ok = readText = b.TryRead(out text2);
					break;
				case PrintServerMessageType.ChannelIcon:
					readText = true;
					break;
				case PrintServerMessageType.Clear or PrintServerMessageType.ScrollToTop or PrintServerMessageType.ChannelShow:
					break;
				default:
					ok = false;
					break;
				}
				Debug.Assert(ok);
				if (!ok) return;
				
				if (readText) {
					int len2 = (size - b.Position) / 2;
					if (len2 > 0) ok = b.TryRead(len2, out text);
				}
				
				_AddMessage(new PrintServerMessage(channel, mtype, text, time, text2));
			}
		}
		
		/// <summary>
		/// Adds <i>s</i> directly to <c>_messages</c> and sets timer.
		/// If <c>!NoNewline</c>, appends <c>"\r\n"</c>.
		/// Used with local server; also with global server when writes the server's process.
		/// </summary>
		internal void LocalWrite_(PrintChannel channel, string text, string caller) {
			if (!NoNewline) text += "\r\n";
			Api.GetSystemTimeAsFileTime(out var time);
			var m = new PrintServerMessage(channel, PrintServerMessageType.Write, text, time, caller);
			_AddMessage(m, true);
		}
		
		/// <summary>
		/// Adds action directly to <c>_messages</c> and sets timer.
		/// Used with local server; also with global server when writes the server's process.
		/// </summary>
		internal void LocalAction_(PrintChannel channel, PrintServerMessageType type, string text, string mark) {
			var m = new PrintServerMessage(channel, type, text, 0, mark);
			_AddMessage(m, true);
		}
		
		void _AddMessage(PrintServerMessage m, bool setTimer = false) {
			_messages.Enqueue(m);
			if (setTimer && !_isLocalTimer) { _timer?.Set(10); _isLocalTimer = true; }
		}
		
		/// <summary>
		/// Gets next message and removes from the queue.
		/// </summary>
		/// <returns><c>false</c> if there are no messages.</returns>
		/// <remarks>
		/// Messages are added to an internal queue when clients call <see cref="print.it"/> etc. They contain the text, time, etc. This function gets the oldest message and removes it from the queue.
		/// </remarks>
		public bool GetMessage(out PrintServerMessage m) {
			if (!_messages.TryDequeue(out m)) return false;
			return true;
		}
		
		/// <summary>
		/// Gets the count of messages in the queue.
		/// </summary>
		public int MessageCount => _messages.Count;
		
		/// <summary>
		/// Let messages don't end with <c>"\r\n"</c>.
		/// </summary>
		/// <remarks>
		/// This can be used for performance, to avoid string copying when using local server. Does not affect performance of global server.
		/// </remarks>
		public bool NoNewline { get; set; }
		
		/// <summary>
		/// Gets mailslot name like <c>@"\\.\mailslot\Au.print\" + sessionId</c>.
		/// </summary>
		internal static string MailslotName_ {
			get {
				if (_mailslotName == null) {
					_mailslotName = @"\\.\mailslot\Au.print\" + process.thisProcessSessionId.ToString();
				}
				return _mailslotName;
			}
		}
		static string _mailslotName;
		
		/// <summary>
		/// Gets waitable timer name like <c>"timer.Au.print"</c>.
		/// </summary>
		internal static string TimerName_ => "timer.Au.print";
		
		/// <summary>
		/// Shared memory variables. Used with global server only.
		/// </summary>
		[StructLayout(LayoutKind.Sequential, Size = 16)] //note: this struct is in shared memory. Size must be same in all library versions.
		internal struct SharedMemoryData_ {
			public byte isServer, isTimer;
		}
		internal static SharedMemoryData_* SM_ => &SharedMemory_.Ptr->outp;
	}
}

namespace Au {
	public static partial class print {
		
		[MethodImpl(MethodImplOptions.NoInlining)] //for stack trace
		internal static void ServerWrite_(PrintChannel channel, string text) {
			text ??= "";
			string caller = script.name;
			
			//if (channel.WriteCallback is { } c) {
			//	text = c(text) ?? "";
			//}
			
			if (s_localServer is { } loc) loc.LocalWrite_(channel, text, caller);
			else s_client.Write(channel, text, caller, PrintServerMessageType.Write);
		}
		
		internal static void ServerAction_(PrintChannel channel, PrintServerMessageType type, string text = null, string mark = null) {
			if (type is PrintServerMessageType.ScrollTo or PrintServerMessageType.Replace) ArgumentException.ThrowIfNullOrEmpty(mark);
			
			if (s_localServer is { } loc) loc.LocalAction_(channel, type, text, mark);
			else s_client.AddAction(channel, type, text, mark);
		}
		
		static readonly _ClientOfGlobalServer s_client = new();
		internal static PrintServer s_localServer; //null if we don't have a local server
		
		/// <summary>
		/// Logs start/end/fail events of <c>miniProgram</c> trigger actions.
		/// Editor displays it in the <b>Recent tasks</b> window.
		/// </summary>
		internal static void TaskEvent_(string s, long id, string sourceFile = null, int sourceLine = 0) {
			Debug.Assert(script.role == SRole.MiniProgram);
			sourceFile = id.ToS() + "\0" + sourceFile + "\0" + sourceLine.ToS(); //trigger action started/ended/failed
			s_client.Write(default, s, sourceFile, PrintServerMessageType.TaskEvent);
		}
		
		unsafe class _ClientOfGlobalServer {
			Handle_ _mailslot;
			WaitableTimer _timer;
			long _sizeWritten;
			
			public void Write(PrintChannel channel, string text, string caller, PrintServerMessageType type) {
				_sizeWritten += _WriteMessage(channel, type, text, caller);
				
				//prevent overflow of mailslot and _messages
				if (_sizeWritten > 1_000_000) {
					while (Api.GetFileSizeEx(_mailslot, out _sizeWritten) && _sizeWritten > 300_000) Thread.Sleep(15);
					//note: these numbers are carefully adjusted for best performance etc
				}
			}
			
			public void AddAction(PrintChannel channel, PrintServerMessageType type, string text, string mark) {
				_WriteMessage(channel, type, text, mark);
			}
			
			[SkipLocalsInit]
			int _WriteMessage(PrintChannel channel, PrintServerMessageType type, string text, string callerOrMark) {
				lock (_lockObj1) {
					if (!_Connect()) return 0;
					
					using var b = new FastBuffer<byte>();
					if (channel.Name != null) {
						b.Write((byte)(128 | (channel.Quiet ? 1 : 0)));
						b.Write(channel.Name, true);
					}
					b.Write(type);
					if (type is PrintServerMessageType.Write or PrintServerMessageType.TaskEvent) {
						Api.GetSystemTimeAsFileTime(out long time);
						b.Write(time);
						if (callerOrMark.NE()) b.Write((byte)0); else { int len = Math.Min(callerOrMark.Length, 255); b.Write((byte)len); b.Write(callerOrMark); }
					} else {
						if (callerOrMark != null) b.Write(callerOrMark, true);
					}
					if (!text.NE()) b.Write(text);
					
					g1:
					bool ok = Api.WriteFile(_mailslot, b.p, b.Position, out _);
					if (!ok && _ReopenMailslot()) goto g1;
					Debug.Assert(ok);
					
					if (!ok) return 0;
					
					if (PrintServer.SM_->isTimer == 0) {
						if (_timer.Set(10)) PrintServer.SM_->isTimer = 1;
					}
					
					return b.Position;
				}
			}
			
			//If last error says that server's mailslot closed, closes client's mailsot/timer and tries to reopen. If reopened, returns true.
			bool _ReopenMailslot() {
				if (lastError.code == Api.ERROR_HANDLE_EOF) { //server's mailslot closed
					_Close();
					if (_Connect()) return true;
				} else {
					Debug.Assert(false);
				}
				return false;
			}
			
			void _Close() {
				if (!_mailslot.Is0) {
					_mailslot.Dispose();
					_timer.Close(); _timer = null;
				}
			}
			
			bool _Connect() {
				if (PrintServer.SM_->isServer == 0) {
					_Close();
					return false;
				}
				
				if (_mailslot.Is0) {
					_mailslot = CreateFile_(PrintServer.MailslotName_, true);
					if (_mailslot.Is0) return false;
					
					_timer = WaitableTimer.Open(PrintServer.TimerName_, noException: true);
					if (_timer == null) {
						_mailslot.Dispose();
						return false;
					}
				}
				
				return true;
			}
		}
	}
}

namespace Au.Types {
	/// <summary>
	/// See <see cref="PrintServerMessage.Type"/>.
	/// </summary>
	public enum PrintServerMessageType : byte {
		/// <summary>
		/// Add line to the output window.
		/// </summary>
		Write,
		
		/// <summary>
		/// Clear the output window.
		/// </summary>
		Clear,
		
		/// <summary>
		/// Used internally to log events such as start/end of trigger actions.
		/// </summary>
		TaskEvent,
		
		/// <summary>
		/// Scroll the output window to the top.
		/// </summary>
		ScrollToTop,
		
		/// <summary>
		/// Scroll the output window to the start of the last <see cref="PrintServerMessage.Mark"/> range.
		/// </summary>
		ScrollTo,
		
		/// <summary>
		/// Replace the text of the last <see cref="PrintServerMessage.Mark"/> range with <see cref="PrintServerMessage.Text"/>.
		/// </summary>
		Replace,
		
		/// <summary>
		/// Make the channel visible.
		/// </summary>
		ChannelShow,
		
		/// <summary>
		/// Set channel icon.
		/// </summary>
		ChannelIcon,
	}
	
	/// <summary>
	/// Contains message text and/or related info.
	/// More info: <see cref="PrintServer"/>, <see cref="PrintServer.GetMessage"/>.
	/// </summary>
	public class PrintServerMessage {
		/// <summary>
		/// Channel name. If <c>null</c> or empty, will use the default channel.
		/// </summary>
		public string Channel { get; }
		
		/// <summary>
		/// Don't make the channel visible when writing text.
		/// </summary>
		public bool Quiet { get; }
		
		/// <summary>
		/// Message type (write, clear, etc).
		/// </summary>
		public PrintServerMessageType Type { get; }
		
		/// <summary>
		/// Message text used with <see cref="PrintServerMessageType.Write"/>.
		/// Replacement text used with <see cref="PrintServerMessageType.Replace"/>.
		/// Icon name used with <see cref="PrintServerMessageType.ChannelIcon"/>.
		/// </summary>
		public string Text { get; set; }
		
		/// <summary>
		/// Message time in <ms>FILETIME</ms> format, UTC.
		/// Used with <see cref="PrintServerMessageType.Write"/>.
		/// To convert to string: <c>DateTime.FromFileTimeUtc(m.TimeUtc).ToLocalTime().ToString()</c>.
		/// </summary>
		public long TimeUtc { get; }
		
		/// <summary>
		/// The <see cref="script.name"/> value of the process.
		/// Used with <see cref="PrintServerMessageType.Write"/>.
		/// </summary>
		public string Caller => _text2;
		
		/// <summary>
		/// Mark name used with <see cref="PrintServerMessageType.ScrollTo"/> and <see cref="PrintServerMessageType.Replace"/>.
		/// </summary>
		public string Mark => _text2;
		
		string _text2;
		
		internal PrintServerMessage(PrintChannel channel, PrintServerMessageType type, string text = null, long time = 0, string text2 = null) {
			Channel = channel.Name;
			Quiet = channel.Quiet;
			Type = type;
			Text = text;
			TimeUtc = time;
			_text2 = text2;
		}
		
		/// <summary>
		/// In editor used for the output history.
		/// </summary>
		[EditorBrowsable(EditorBrowsableState.Never)]
		public string TimeAndCallerString => Channel.NE()
			? $"{DateTime.FromFileTimeUtc(TimeUtc).ToLocalTime()}  |  {Caller}"
			: $"{DateTime.FromFileTimeUtc(TimeUtc).ToLocalTime()}  |  {Caller}  |  {Channel}";
	}
}
