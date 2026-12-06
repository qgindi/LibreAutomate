namespace LA;

/// <summary>
/// Simple queue that allows to get and replace any item.
/// </summary>
class QueueArray<T> {
	T[] _a;
	int _head, _count;
	
	public QueueArray() { _a = []; }
	
	public QueueArray(int capacity) { _a = new T[capacity]; }
	
	public int Count => _count;
	
	public void Enqueue(T item) {
		if (_count == _a.Length) _Grow();
		
		_a[(_head + _count) % _a.Length] = item;
		_count++;
	}
	
	public T Dequeue() {
		if (_count == 0) throw new InvalidOperationException("Queue is empty.");
		
		int i = _head;
		_head = (_head + 1) % _a.Length;
		_count--;
		
		return _a[i];
	}
	
	public ref T this[int i] {
		get {
			if ((uint)i >= (uint)_count) throw new ArgumentOutOfRangeException(nameof(i));
			return ref _a[(_head + i) % _a.Length];
		}
	}
	
	public ref T this[Index i] => ref this[i.GetOffset(_count)];
	
	void _Grow() {
		if (_a.Length == 0) {
			_a = new T[4];
		} else {
			var a = new T[_a.Length * 2];
			
			int first = Math.Min(_count, _a.Length - _head);
			Array.Copy(_a, _head, a, 0, first);
			Array.Copy(_a, 0, a, first, _count - first);
			
			_a = a;
			_head = 0;
		}
	}
}
