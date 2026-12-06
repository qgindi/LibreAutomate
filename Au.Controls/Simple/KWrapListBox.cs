using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Au.Controls;

public class KWrapListBox : ListBox {
	static readonly Style _itemStyle = XamlResources.Dictionary["WrapListBoxItem"] as Style;
	
	public KWrapListBox() {
		var wrapPanel = new FrameworkElementFactory(typeof(WrapPanel));
		wrapPanel.SetValue(WrapPanel.OrientationProperty, Orientation.Vertical);
		ItemsPanel = new ItemsPanelTemplate(wrapPanel);
		ItemContainerStyle = _itemStyle;
		ScrollViewer.SetVerticalScrollBarVisibility(this, ScrollBarVisibility.Disabled);
	}
	
	public Brush SelectedItemBackground { get; set; }
	
	protected override void OnSelectionChanged(SelectionChangedEventArgs e) {
		foreach (var v in e.RemovedItems.OfType<ListBoxItem>()) {
			v.ClearValue(ListBoxItem.BorderBrushProperty);
			v.ClearValue(ListBoxItem.BackgroundProperty);
		}
		foreach (var v in e.AddedItems.OfType<ListBoxItem>()) {
			var dark = WpfUtil_.IsHighContrastDark;
			v.SetValue(ListBoxItem.BorderBrushProperty, dark ? Brushes.Orange : Brushes.MediumPurple);
			if (!dark && SelectedItemBackground is { } k) v.SetValue(ListBoxItem.BackgroundProperty, k);
		}
		base.OnSelectionChanged(e);
	}
	
	protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e) {
		if (!IsKeyboardFocusWithin) _restoreFocus = new();
		base.OnPreviewMouseLeftButtonDown(e);
	}
	
	FocusRestorer _restoreFocus;
	
	protected override void OnMouseLeave(MouseEventArgs e) {
		if (_restoreFocus != default) {
			if (IsKeyboardFocusWithin) _restoreFocus.Restore();
			_restoreFocus = default;
		}
		base.OnMouseLeave(e);
	}
}
