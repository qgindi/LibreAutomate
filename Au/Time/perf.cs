namespace Au {
	/// <summary>
	/// Code execution time measurement with high precision (API <ms>QueryPerformanceCounter</ms>).
	/// </summary>
	public static class perf {
		static readonly double s_freqMCS = Api.QueryPerformanceFrequency(out long f) ? 1_000_000d / f : 0d, s_freqMS = s_freqMCS / 1000d;
		//note: don't use static ctor. Makes some simplest functions much slower.
		
		/// <summary>
		/// Gets the number of microseconds elapsed since Windows startup. Uses the high-resolution system timer (API <ms>QueryPerformanceCounter</ms>).
		/// </summary>
		/// <remarks>
		/// This function is used to measure time differences with 1 microsecond precision, like <c>var t1=perf.mcs; ... var t2=perf.mcs; var diff=t2-t1;</c>.
		/// Independent of computer clock time changes.
		/// See also: <ms>Acquiring high-resolution time stamps</ms>.
		/// </remarks>
		/// <seealso cref="perf"/>
		public static long mcs { get { Api.QueryPerformanceCounter(out var t); return (long)(t * s_freqMCS); } }
		
		/// <summary>
		/// Gets the number of milliseconds elapsed since Windows startup. Uses the high-resolution system timer (API <ms>QueryPerformanceCounter</ms>).
		/// </summary>
		/// <remarks>
		/// This function is used to measure time differences with 1 ms precision, like <c>var t1=perf.ms; ... var t2=perf.ms; var diff=t2-t1;</c>.
		/// The return value equals <see cref="mcs"/>/1000 but is slightly different than of <see cref="Environment.TickCount64"/> and most Windows API. Never compare times returned by different functions.
		/// Independent of computer clock time changes.
		/// </remarks>
		public static long ms { get { Api.QueryPerformanceCounter(out var t); return (long)(t * s_freqMS); } }
		
		/// <summary>
		/// Performs time measurements and stores measurement data.
		/// </summary>
		/// <remarks>
		/// Static functions of <see cref="perf"/> class use a single static variable of this type to perform measurements.
		/// Use a variable of this type instead when you want to have multiple independent measurements. See <see cref="perf.local"/>.
		/// Variables of this type usually are used as local (in single function), but also can be used anywhere (class fields, unmanaged memory).
		/// This type is a struct (value type), and not small (184 bytes). Don't use it as a function parameter without ref. To share a variable between functions use a field in your class.
		/// Don't need to dispose variables of this type. The <see cref="Dispose"/> function just calls <see cref="NW"/>.
		/// </remarks>
		public struct Instance : IDisposable {
			static Instance() {
				//Prevent JIT delay when calling Next etc
				perf.next(); perf.nw(); perf.first(); //JIT-compiles everything we need. s_enabled prevents calling print.it etc.
				s_enabled = true;
			}
			
			readonly static bool s_enabled;
			const int c_nElem = 16;
			
			[InlineArray(c_nElem)]
			struct _ArrayLong { long _0; }
			
			[InlineArray(c_nElem)]
			struct _ArrayChar { char _0; }
			
			_ArrayLong _a;
			_ArrayChar _m;
			volatile int _counter;
			bool _incremental;
			int _nMeasurements; //used with incremental to display n measurements and average times
			long _time0;
			
			/// <summary>See <see cref="perf.incremental"/>.</summary>
			/// <example>
			/// <code><![CDATA[
			/// var p1 = new perf.Instance { Incremental = true };
			/// for(int i = 0; i < 5; i++) {
			/// 	Thread.Sleep(100); //not included in the measurement
			/// 	p1.First();
			/// 	Thread.Sleep(30); //will make sum ~150000
			/// 	p1.Next();
			/// 	Thread.Sleep(10); //will make sum ~50000
			/// 	p1.Next();
			/// 	Thread.Sleep(100); //not included in the measurement
			/// }
			/// p1.Write(); //speed:  154317  51060  (205377)
			/// p1.Incremental = false;
			/// ]]></code>
			/// </example>
			public bool Incremental {
				get => _incremental;
				set {
					if (_incremental = value) {
						_a[..].Clear();
						_nMeasurements = 0;
					}
				}
			}
			
			/// <summary><see cref="perf.first()"/></summary>
			public void First() {
				if (!s_enabled) return; //called by the static ctor
				Api.QueryPerformanceCounter(out _time0);
				_counter = 0;
				_nMeasurements++;
			}
			
			/// <summary><see cref="perf.next"/></summary>
			public void Next(char cMark = default) {
				if (!s_enabled) return; //called by the static ctor
				int n = _counter; if (n >= c_nElem) return;
				_counter++;
				Api.QueryPerformanceCounter(out long pc);
				long t = pc - _time0;
				if (_incremental) _a[n] += t; else _a[n] = t;
				_m[n] = cMark;
			}
			
			/// <summary>
			/// Calls <see cref="Next"/> and <see cref="Write"/>.
			/// </summary>
			/// <param name="cMark">A character to add to the results string like <c>"A=150"</c>.</param>
			[MethodImpl(MethodImplOptions.NoInlining)]
			public void NW(char cMark = default) { Next(cMark); Write(); }
			
			/// <summary>
			/// Calls <see cref="NW"/>, which calls <see cref="Next"/> and <see cref="Write"/>.
			/// </summary>
			/// <remarks>
			/// Don't need to dispose variables of this type. This function just allows to use <c>using</c> instead of <see cref="NW"/>. See example.
			/// 
			/// If <see cref="Incremental"/>, calls just <see cref="Write"/>.
			/// </remarks>
			/// <example>
			/// <code><![CDATA[
			/// using(var p1 = perf.local()) { //p1.First();
			/// 	1.ms();
			/// 	p1.Next();
			/// 	1.ms();
			/// } //p1.NW();
			/// ]]></code>
			/// </example>
			public void Dispose() {
				if (!_incremental) Next();
				Write();
			}
			
			/// <summary>
			/// Formats a string from time values collected by calling <see cref="First"/> and <see cref="Next"/>, and shows it in the output.
			/// The string contains the number of microseconds of each code execution between calling <c>First</c> and each <c>Next</c>.
			/// </summary>
			public void Write() {
				if (!s_enabled) return; //called by the static ctor
				print.it(ToString());
			}
			
			/// <summary>
			/// Formats a string from time values collected by calling <see cref="First"/> and <see cref="Next"/>.
			/// The string contains the number of microseconds of each code execution between calling <c>First</c> and each <c>Next</c>.
			/// </summary>
			public override string ToString() {
				using (new StringBuilder_(out var b)) {
					b.Append("speed:");
					_Results(Math.Min(_counter, c_nElem), b, null);
					return b.ToString();
				}
			}
			
			/// <summary>
			/// Return array of time values collected by calling <see cref="First"/> and <see cref="Next"/>.
			/// Each element is the number of microseconds of each code execution between calling <c>First</c> and each <c>Next</c>.
			/// </summary>
			public long[] ToArray() {
				int n = Math.Min(_counter, c_nElem);
				var a = new long[n];
				_Results(n, null, a);
				return a;
			}
			
			void _Results(int n, StringBuilder b, long[] a) {
				if (n == 0) return;
				bool average = false; int nMeasurements = 1;
				
				g1:
				double t = 0d, tPrev = 0d;
				for (int i = 0; i < n; i++) {
					t = s_freqMCS * _a[i];
					double d = t - tPrev; tPrev = t; //could add 0.5 to round up, but assume that QueryPerformanceCounter call time is 0 - 0.5.
					if (average) d /= nMeasurements;
					long dLong = (long)d;
					if (b != null) {
						b.Append("  ");
						if (_m[i] != default) b.Append(_m[i]).Append('=');
						b.Append(dLong);
					} else {
						a[i] = dLong;
					}
				}
				if (b == null) return;
				
				if (n > 1) {
					if (average) t /= nMeasurements;
					b.Append("  (").Append((long)t).Append(")");
				}
				
				if (!average && _incremental && (nMeasurements = _nMeasurements) > 1) {
					average = true;
					b.Append(";  measured ").Append(nMeasurements).Append(" times, average");
					goto g1;
				}
			}
			
			/// <summary>
			/// Gets the number of microseconds between <see cref="First"/> and the last <see cref="Next"/>.
			/// </summary>
			public long TimeTotal {
				get {
					int n = _counter;
					if (n == 0) return 0;
					if (n > c_nElem) n = c_nElem;
					return (long)(s_freqMCS * _a[n - 1]);
				}
			}
		}
		
		/// <summary>
		/// This static variable is used by the static functions.
		/// </summary>
		static Instance s_static;
		
		/// <summary>
		/// Creates and returns new <see cref="Instance"/> variable and calls its <see cref="Instance.First"/>.
		/// </summary>
		public static Instance local() {
			var R = new Instance();
			R.First();
			return R;
		}
		
		/// <summary>
		/// If <c>true</c>, times of each new <c>first next next...</c> measurement are added to previous measurement times.
		/// Finally you can call <see cref="write"/> or <see cref="toString"/> to get the sums.
		/// Usually used to measure code in loops. See example.
		/// </summary>
		/// <example>
		/// <code><![CDATA[
		/// perf.incremental = true;
		/// for(int i = 0; i < 5; i++) {
		/// 	Thread.Sleep(100); //not included in the measurement
		/// 	perf.first();
		/// 	Thread.Sleep(30); //will make sum ~150000
		/// 	perf.next();
		/// 	Thread.Sleep(10); //will make sum ~50000
		/// 	perf.next();
		/// 	Thread.Sleep(100); //not included in the measurement
		/// }
		/// perf.write(); //speed:  154317  51060  (205377)
		/// perf.incremental = false;
		/// ]]></code>
		/// </example>
		public static bool incremental {
			get => s_static.Incremental;
			set => s_static.Incremental = value;
		}
		
		/// <summary>
		/// Stores current time in the first element of an internal array.
		/// </summary>
		public static void first() => s_static.First();
		
		/// <summary>
		/// Stores current time in next element of an internal array.
		/// </summary>
		/// <remarks>
		/// Don't call <c>next</c> more than 16 times after <see cref="first"/>, because the array size is fixed.
		/// </remarks>
		/// <param name="cMark">A character to mark this time in the results string, like <c>"A=150"</c>.</param>
		public static void next(char cMark = default) => s_static.Next(cMark);
		
		/// <summary>
		/// Calls <see cref="next"/> and <see cref="write"/>.
		/// </summary>
		/// <param name="cMark">A character to add to the results string like <c>"A=150"</c>.</param>
		public static void nw(char cMark = default) => s_static.NW(cMark);
		
		/// <summary>
		/// Formats a string from time values collected by calling <see cref="first"/> and <see cref="next"/>, and shows it in the output.
		/// The string contains the number of microseconds of each code execution between calling <see cref="first"/> and each <see cref="next"/>.
		/// </summary>
		/// <example>
		/// <code><![CDATA[
		/// perf.first(100);
		/// CODE1;
		/// perf.next();
		/// CODE2;
		/// perf.next();
		/// perf.write(); //speed:  timeOfCODE1  timeOfCODE2  (totalTime)
		/// ]]></code>
		/// </example>
		public static void write() => s_static.Write();
		
		/// <summary>
		/// Formats a string from time values collected by calling <see cref="first"/> and <see cref="next"/>.
		/// The string contains the number of microseconds of each code execution between calling <see cref="first"/> and each <see cref="next"/>.
		/// </summary>
		public static string toString() => s_static.ToString();
		
		/// <summary>
		/// Return array of time values collected by calling <see cref="first"/> and <see cref="next"/>.
		/// Each element is the number of microseconds of each code execution between calling <see cref="first"/> and each <see cref="next"/>.
		/// </summary>
		public static long[] toArray() => s_static.ToArray();
		
		/// <summary>
		/// Gets the number of microseconds between <see cref="first"/> and the last <see cref="next"/>.
		/// </summary>
		public static long timeTotal => s_static.TimeTotal;
		
		/// <summary>
		/// Executes some code in loop for the specified amount of time. It should make CPU to run at full speed.
		/// </summary>
		/// <param name="timeMilliseconds">How long to speed up CPU, milliseconds. The minimal required time probably is about 100 ms, but depends on CPU.</param>
		/// <remarks>
		/// Code speed measurements often are misleading because of variable CPU speed. Most CPU don't run at full speed when not actively used.
		/// 
		/// You can make CPU speed constant in <b>Control Panel > Power Options > ... Advanced > Processor power management > Minimum or maximum power state</b>.
		/// There are programs that show current CPU speed. For example HWMonitor.
		/// </remarks>
		public static void cpu(int timeMilliseconds = 200) {
			int n = 0;
			for (long t0 = mcs; mcs - t0 < timeMilliseconds * 1000L; n++) { }
			//print.it(n);
		}
		
		/// <summary>
		/// Gets a reference to a <see cref="Instance"/> variable in shared memory.
		/// </summary>
		/// <remarks>
		/// The variable can be used by multiple processes, for example to measure process startup time.
		/// Note: slow first time in process, eg 2 ms, because JIT-compiles code and opens shared memory.
		/// </remarks>
		/// <example>
		/// <code><![CDATA[
		/// ref var p = ref perf.shared;
		/// p.First();
		/// //or
		/// perf.shared.First();
		/// ]]></code>
		/// </example>
		public static unsafe ref Instance shared => ref SharedMemory_.Ptr->perf;
	}
}
