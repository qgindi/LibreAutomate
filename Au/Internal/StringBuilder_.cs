namespace Au.More;

/// <summary>
/// Provides a cached reusable instance of <c>StringBuilder</c> per thread. It's an optimization that reduces the number of instances constructed and collected.
/// Used like <c>using(new StringBuilder_(out var b)) { b.Append("example"); var s = b.ToString(); }</c>.
/// </summary>
/// <remarks>
/// This is a modified copy of the .NET internal <c>StringBuilderCache</c> class.
/// </remarks>
struct StringBuilder_ : IDisposable {
	StringBuilder _sb;
	
	/// <summary>
	/// The cached <c>StringBuilder</c> has this <c>Capacity</c>. The cache is not used if <i>capacity</i> is bigger.
	/// </summary>
	public const int Capacity = 2000;
	
	[ThreadStatic] static StringBuilder t_cached;
	
	/// <summary>
	/// Gets a new or cached/cleared <c>StringBuilder</c> of the specified or bigger capacity.
	/// </summary>
	/// <param name="capacity">
	/// Min needed <c>StringBuilder.Capacity</c>. If less than <c>Capacity</c> (2000), uses <c>Capacity</c>. If more than <c>Capacity</c>, does not use the cache.
	/// Use this parameter only when the needed capacity is variable; else either use default if need default or smaller, or don't use <c>StringBuilder_</c> if need bigger.
	/// </param>
	public StringBuilder_(out StringBuilder sb, int capacity = Capacity) {
		if (capacity <= Capacity) {
			capacity = Capacity;
			var b = t_cached;
			if (b != null) {
				t_cached = null;
				b.Clear();
				sb = _sb = b;
				return;
			}
		}
		sb = _sb = new StringBuilder(capacity);
	}
	
	/// <summary>
	/// Releases the <c>StringBuilder</c> to the cache.
	/// </summary>
	public void Dispose() {
		if (_sb != null) {
			if (_sb.Capacity == Capacity) t_cached = _sb;
			_sb = null;
		}
	}
}

#if false //currently not used
/// <summary>
/// Provides a cached <c>StringBuilder</c> for find/replace operations.
/// Appends source string parts before/after found parts. The caller appends replacements.
/// </summary>
struct StringReplacementBuilder_ : IDisposable {
	string _s;
	StringBuilder _b;
	StringBuilder_ _cache;
	int _i;
	bool _finished;
	
	public StringReplacementBuilder_(string s) {
		Not_.Null(s);
		_s = s;
	}
	
	/// <summary>
	/// Call this for each found substring.
	/// Appends the source string's part from previous <i>end</i> (or 0) to <i>start</i>.
	/// </summary>
	/// <param name="start">The start offset of the substring.</param>
	/// <param name="end">The end offset of the substring.</param>
	/// <returns>The <c>StringBuilder</c> for appending a replacement.</returns>
	public StringBuilder Found(int start, int end) {
		if (_finished) throw new InvalidOperationException();
		if (_b == null) _cache = new(out _b, _s.Length + _s.Length / 16 + 100);
		_b.Append(_s[_i..start]);
		_i = end;
		return _b;
	}
	
	/// <summary>
	/// Call this finally if don't need result as <c>string</c>. Else call <see cref="Result"/>.
	/// Appends the source string's part from previous <i>end</i> to the end.
	/// </summary>
	/// <returns>The <c>StringBuilder</c> that contains the final text. Returns <c>null</c> if <c>Found</c> never called.</returns>
	public StringBuilder Finally() {
		if (_finished) throw new InvalidOperationException();
		if (_b != null) {
			_b.Append(_s[_i..]);
			_s = _b.ToString();
		}
		_finished = true;
		return _b;
	}
	
	/// <summary>
	/// Call this finally if need result as <c>string</c>. Else call <see cref="Finally"/>.
	/// If need, appends the source string's part from previous <i>end</i> to the end.
	/// </summary>
	/// <value>Returns <c>b.ToString()</c> if there were replacements. Else returns the source string.</value>
	public string Result {
		get {
			if (!_finished) Finally();
			return _s;
		}
	}
	
	/// <summary>
	/// Releases the <c>StringBuilder</c> to the cache.
	/// </summary>
	public void Dispose() {
		if (_b != null) {
			_cache.Dispose();
			_b = null;
		}
	}
}
#endif
