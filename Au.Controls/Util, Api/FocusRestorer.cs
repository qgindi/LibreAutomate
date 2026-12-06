using System.Windows;
using System.Windows.Input;

namespace Au.Controls;

/// <summary>
/// Gets the focused WPF element or native control of this thread. Later makes it focused again.
/// </summary>
public readonly record struct FocusRestorer {
	readonly IInputElement _wpf;
	readonly wnd _native;
	
	public FocusRestorer() {
		_wpf = Keyboard.FocusedElement;
		if (_wpf == null) {
			_native = Api.GetFocus();
			if (!_native.Is0 && _native.ClassNameIs("HwndWrapper[*")) _native = default;
		}
	}
	
	public void Restore() {
		if (!_native.Is0) {
			if (_native.IsVisible) Api.SetFocus(_native);
		} else {
			if (_wpf is UIElement u && u.IsVisible && u.IsEnabled) u.Focus();
			else if (_wpf is ContentElement c && c.IsEnabled) c.Focus();
		}
	}
}
