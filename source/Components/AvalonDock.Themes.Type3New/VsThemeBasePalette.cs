namespace AvalonDock.Themes.Type3New
{
	/// <summary>
	/// Built-in Visual Studio palettes that <see cref="VsThemeExtension"/> can use as the base for a custom theme file.
	/// </summary>
	/// <remarks>
	/// The custom file's colors are layered on top of the base palette, so partial files (such as VS2026 JSON
	/// override files) still produce a complete theme. A VS2022 base also selects the VS2022 control
	/// templates; a VS2015 base, or <see cref="None"/>, keeps the classic templates.
	/// </remarks>
	public enum VsThemeBasePalette
	{
		/// <summary>No base palette: only the colors in the file are used.</summary>
		None = 0,

		/// <summary>The built-in Visual Studio 2022 Dark palette, with the VS2022 control templates.</summary>
		VS2022Dark,

		/// <summary>The built-in Visual Studio 2022 Light palette, with the VS2022 control templates.</summary>
		VS2022Light,

		/// <summary>The built-in Visual Studio 2022 Blue palette, with the VS2022 control templates.</summary>
		VS2022Blue,

		/// <summary>The built-in Visual Studio 2015 Dark palette, with the classic control templates.</summary>
		VS2015Dark,

		/// <summary>The built-in Visual Studio 2015 Light palette, with the classic control templates.</summary>
		VS2015Light,

		/// <summary>The built-in Visual Studio 2015 Blue palette, with the classic control templates.</summary>
		VS2015Blue,
	}
}