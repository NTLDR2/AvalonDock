#nullable enable
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using AvalonDock.Core;
using AvalonDock.Mvvm;
using NUnit.Framework;

namespace AvalonDockTest;

/// <summary>
/// Unit tests verifying <see cref="DockableBase"/> implements <see cref="IDockable"/>
/// and raises <see cref="INotifyPropertyChanged"/> notifications accurately.
/// </summary>
[TestFixture]
public class DockableBaseSetPropertyTests
{
	private sealed class PlainDockable : DockableBase
	{
	}

	[Test]
	public void ImplementsINotifyPropertyChanged()
	{
		var d = new PlainDockable();
		Assert.That(d, Is.AssignableTo<INotifyPropertyChanged>());
	}

	[Test]
	public void ImplementsIDockable()
	{
		var d = new PlainDockable();
		Assert.That(d, Is.AssignableTo<IDockable>());
	}

	[Test]
	public void SetProperty_RaisesPropertyChanged()
	{
		var d = new PlainDockable();
		var props = new List<string>();
		d.PropertyChanged += (_, e) => props.Add(e.PropertyName!);

		d.Id = "x";
		d.Title = "t";
		d.CanClose = false;

		Assert.That(props, Is.EqualTo(new[] { "Id", "Title", "CanClose" }));
	}

	[Test]
	public void SetProperty_DoesNotRaise_WhenSameValue()
	{
		var d = new PlainDockable { Id = "same" };

		var raised = false;
		d.PropertyChanged += (_, _) => raised = true;

		d.Id = "same";
		Assert.That(raised, Is.False);
	}

	[Test]
	public void DefaultValues_MatchExpected()
	{
		var d = new PlainDockable();

		Assert.That(d.Id, Is.EqualTo(string.Empty));
		Assert.That(d.Title, Is.EqualTo(string.Empty));
		Assert.That(d.Context, Is.Null);
		Assert.That(d.Owner, Is.Null);
		Assert.That(d.Factory, Is.Null);
		Assert.That(d.CanClose, Is.True);
		Assert.That(d.CanPin, Is.True);
		Assert.That(d.CanFloat, Is.True);
		Assert.That(d.CanDrag, Is.True);
		Assert.That(d.CanDrop, Is.True);
		Assert.That(d.IsModified, Is.False);
		Assert.That(d.IsActive, Is.False);
		Assert.That(d.DockState, Is.EqualTo(DockState.Docked));
		Assert.That(d.OnClose(), Is.True);
	}
}

/// <summary>
/// Unit tests verifying <see cref="ToolboxBase"/> implements <see cref="IToolbox"/>
/// and raises change notifications across toolbox-specific properties.
/// </summary>
[TestFixture]
public class ToolboxBasePropertyNotificationTests
{
	private sealed class PlainToolbox : ToolboxBase
	{
		public PlainToolbox()
		{
			Id = "plain";
			Title = "Plain";
			Zone = DockZone.LeftTop;
		}
	}

	[Test]
	public void ImplementsIToolboxAndIDockable()
	{
		var t = new PlainToolbox();
		Assert.That(t, Is.AssignableTo<IToolbox>());
		Assert.That(t, Is.AssignableTo<IDockable>());
	}

	[Test]
	public void DefaultValues_MatchExpected()
	{
		var t = new PlainToolbox();

		Assert.That(t.Id, Is.EqualTo("plain"));
		Assert.That(t.Title, Is.EqualTo("Plain"));
		Assert.That(t.Zone, Is.EqualTo(DockZone.LeftTop));
		Assert.That(t.IsOpenByDefault, Is.False);
		Assert.That(t.IsOpen, Is.False);
		Assert.That(t.Icon, Is.Null);
		Assert.That(t.ToolTipText, Is.Null);
	}

	[Test]
	public void Zone_RaisesPropertyChanged()
	{
		var t = new PlainToolbox();
		var changed = false;
		t.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(ToolboxBase.Zone))
			{
				changed = true;
			}
		};

		t.Zone = DockZone.BottomRight;

		Assert.That(changed, Is.True);
		Assert.That(t.Zone, Is.EqualTo(DockZone.BottomRight));
	}

	[Test]
	public void IsOpen_RaisesPropertyChanged()
	{
		var t = new PlainToolbox();
		var changed = false;
		t.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(ToolboxBase.IsOpen))
			{
				changed = true;
			}
		};

		t.IsOpen = true;

		Assert.That(changed, Is.True);
		Assert.That(t.IsOpen, Is.True);
	}

	[Test]
	public void Icon_RaisesPropertyChanged()
	{
		var t = new PlainToolbox();
		var changed = false;
		t.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(ToolboxBase.Icon))
			{
				changed = true;
			}
		};

		var icon = new object();
		t.Icon = icon;

		Assert.That(changed, Is.True);
		Assert.That(t.Icon, Is.SameAs(icon));
	}
}

/// <summary>
/// Unit tests verifying <see cref="DockBase"/>, <see cref="Document"/>, and <see cref="Tool"/>.
/// </summary>
[TestFixture]
public class DockAndLeafViewModelTests
{
	private sealed class PlainDock : DockBase
	{
	}

	[Test]
	public void DockBase_DefaultValues()
	{
		var dock = new PlainDock();
		Assert.That(dock, Is.AssignableTo<IDock>());
		Assert.That(dock.VisibleDockables, Is.Null);
		Assert.That(dock.ActiveDockable, Is.Null);
		Assert.That(dock.DefaultDockable, Is.Null);
		Assert.That(dock.FocusedDockable, Is.Null);
		Assert.That(dock.CanGoBack, Is.False);
		Assert.That(dock.CanGoForward, Is.False);
	}

	[Test]
	public void Document_And_Tool_ImplementIDockable()
	{
		var doc = new Document();
		var tool = new Tool();
		Assert.That(doc, Is.AssignableTo<IDockable>());
		Assert.That(tool, Is.AssignableTo<IDockable>());

		var changed = false;
		doc.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(Document.Title))
			{
				changed = true;
			}
		};

		doc.Title = "Doc1";
		Assert.That(changed, Is.True);
		Assert.That(doc.Title, Is.EqualTo("Doc1"));
	}
}

/// <summary>
/// Verifies <see cref="DockLayoutService"/> accepts any <see cref="IToolbox"/> implementation
/// regardless of concrete base class (e.g., <see cref="ToolboxBase"/> alongside custom MVVM screens).
/// </summary>
[TestFixture]
public class DockLayoutServiceHeterogeneousToolboxTests
{
	private sealed class PlainLeft : ToolboxBase
	{
		public PlainLeft()
		{
			Id = "plain-left";
			Title = "PL";
			Zone = DockZone.LeftTop;
		}
	}

	private sealed class CustomRightToolbox : INotifyPropertyChanged, IToolbox
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string Id { get; set; } = "custom-right";
		public string Title { get; set; } = "CR";
		public object? Context { get; set; }
		public IDockable? Owner { get; set; }
		public IFactory? Factory { get; set; }
		public bool CanClose { get; set; } = true;
		public bool CanPin { get; set; } = true;
		public bool CanFloat { get; set; } = true;
		public bool CanDrag { get; set; } = true;
		public bool CanDrop { get; set; } = true;
		public bool IsModified { get; set; }
		public bool IsActive { get; set; }
		public DockState DockState { get; set; } = DockState.Docked;
		public string? ToolTipText { get; set; }
		public DockZone Zone { get; set; } = DockZone.RightTop;
		public string? Shortcut { get; set; }
		public bool IsOpenByDefault { get; set; }
		public bool IsOpen { get; set; }
		public object? Icon { get; set; }

		public bool OnClose() => true;

		public void OnSelected() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsActive)));
	}

	[Test]
	public void MixedToolboxTypes_AreGroupedByAlignment_AndResolvable()
	{
		var left = new PlainLeft();
		var right = new CustomRightToolbox();
		var service = new DockLayoutService(new IToolbox[] { left, right });

		var toolDocks = service.Layout.VisibleDockables!
			.OfType<IToolDock>().ToList();

		Assert.That(toolDocks.Count, Is.EqualTo(2));
		Assert.That(toolDocks.Any(td => td.Alignment == DockAlignment.Left), Is.True);
		Assert.That(toolDocks.Any(td => td.Alignment == DockAlignment.Right), Is.True);
		Assert.That(service.Anchorables.ToList(), Is.EquivalentTo(new IToolbox[] { left, right }));
		Assert.That(service.GetAnchorable<PlainLeft>(), Is.SameAs(left));
		Assert.That(service.GetAnchorable<CustomRightToolbox>(), Is.SameAs(right));
	}
}