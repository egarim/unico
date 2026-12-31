using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;

namespace Unico;

/// <summary>
/// How the stock controls look in a terminal. Fluent draws them with one-pixel lines and icon-font glyphs,
/// neither of which survives on a character grid, so the common ones get cell-sized templates here:
/// a button is a coloured bar, a check box is "[x]", focus is a colour change.
/// The console host adds them when the first window is created; a style the app defines itself wins.
/// </summary>
// ponytail: templates for Button, CheckBox, RadioButton, ToggleSwitch, ProgressBar and Slider; one-line sizes for
// TextBox, ComboBox, ToggleButton and the rows of lists, drop-downs and menus. The rest is Fluent as it comes.
public static class ConsoleTheme
{
	private const string Surface = "#FF30303E", Focus = "#FF966EFF", Pressed = "#FFE87D3E", Text = "#FFE6E6EC", Dim = "#FF787887";

	private static readonly string Xaml = $$"""
		<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

		  <Style TargetType="Button">
		    <Setter Property="Background" Value="{{Surface}}" />
		    <Setter Property="Foreground" Value="{{Text}}" />
		    <Setter Property="Padding" Value="16,0" />
		    <Setter Property="UseSystemFocusVisuals" Value="False" />
		    <Setter Property="Template">
		      <Setter.Value>
		        <ControlTemplate TargetType="Button">
		          <Grid x:Name="Root" Background="{TemplateBinding Background}" MinHeight="16">
		            <VisualStateManager.VisualStateGroups>
		              <VisualStateGroup x:Name="CommonStates">
		                <VisualState x:Name="Normal" />
		                <VisualState x:Name="PointerOver">
		                  <VisualState.Setters><Setter Target="Root.Background" Value="#FF44445A" /></VisualState.Setters>
		                </VisualState>
		                <VisualState x:Name="Pressed">
		                  <VisualState.Setters><Setter Target="Root.Background" Value="{{Pressed}}" /></VisualState.Setters>
		                </VisualState>
		                <VisualState x:Name="Disabled">
		                  <VisualState.Setters><Setter Target="Content.Foreground" Value="{{Dim}}" /></VisualState.Setters>
		                </VisualState>
		              </VisualStateGroup>
		              <VisualStateGroup x:Name="FocusStates">
		                <VisualState x:Name="Focused">
		                  <VisualState.Setters><Setter Target="Root.Background" Value="{{Focus}}" /></VisualState.Setters>
		                </VisualState>
		                <VisualState x:Name="PointerFocused" />
		                <VisualState x:Name="Unfocused" />
		              </VisualStateGroup>
		            </VisualStateManager.VisualStateGroups>
		            <ContentPresenter x:Name="Content" Content="{TemplateBinding Content}" Foreground="{TemplateBinding Foreground}"
		                              Margin="{TemplateBinding Padding}" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"
		                              VerticalAlignment="{TemplateBinding VerticalContentAlignment}" />
		          </Grid>
		        </ControlTemplate>
		      </Setter.Value>
		    </Setter>
		  </Style>

		  <Style TargetType="CheckBox">
		    <Setter Property="Foreground" Value="{{Text}}" />
		    <Setter Property="UseSystemFocusVisuals" Value="False" />
		    <Setter Property="MinWidth" Value="0" />
		    <Setter Property="Template">
		      <Setter.Value>
		        <ControlTemplate TargetType="CheckBox">
		          <StackPanel x:Name="Root" Orientation="Horizontal" Height="16" Background="Transparent">
		            <VisualStateManager.VisualStateGroups>
		              <VisualStateGroup x:Name="CheckStates">
		                <VisualState x:Name="Unchecked" />
		                <VisualState x:Name="Checked">
		                  <VisualState.Setters><Setter Target="Mark.Text" Value="[x]" /></VisualState.Setters>
		                </VisualState>
		                <VisualState x:Name="Indeterminate">
		                  <VisualState.Setters><Setter Target="Mark.Text" Value="[-]" /></VisualState.Setters>
		                </VisualState>
		              </VisualStateGroup>
		              <VisualStateGroup x:Name="FocusStates">
		                <VisualState x:Name="Focused">
		                  <VisualState.Setters><Setter Target="Root.Background" Value="{{Focus}}" /></VisualState.Setters>
		                </VisualState>
		                <VisualState x:Name="PointerFocused" />
		                <VisualState x:Name="Unfocused" />
		              </VisualStateGroup>
		            </VisualStateManager.VisualStateGroups>
		            <TextBlock x:Name="Mark" Text="[ ]" Foreground="{TemplateBinding Foreground}" Margin="0,0,8,0" />
		            <ContentPresenter Content="{TemplateBinding Content}" Foreground="{TemplateBinding Foreground}" />
		          </StackPanel>
		        </ControlTemplate>
		      </Setter.Value>
		    </Setter>
		  </Style>

		  <Style TargetType="RadioButton">
		    <Setter Property="Foreground" Value="{{Text}}" />
		    <Setter Property="UseSystemFocusVisuals" Value="False" />
		    <Setter Property="MinWidth" Value="0" />
		    <Setter Property="Template">
		      <Setter.Value>
		        <ControlTemplate TargetType="RadioButton">
		          <StackPanel x:Name="Root" Orientation="Horizontal" Height="16" Background="Transparent">
		            <VisualStateManager.VisualStateGroups>
		              <VisualStateGroup x:Name="CheckStates">
		                <VisualState x:Name="Unchecked" />
		                <VisualState x:Name="Checked">
		                  <VisualState.Setters><Setter Target="Mark.Text" Value="(•)" /></VisualState.Setters>
		                </VisualState>
		                <VisualState x:Name="Indeterminate" />
		              </VisualStateGroup>
		              <VisualStateGroup x:Name="FocusStates">
		                <VisualState x:Name="Focused">
		                  <VisualState.Setters><Setter Target="Root.Background" Value="{{Focus}}" /></VisualState.Setters>
		                </VisualState>
		                <VisualState x:Name="PointerFocused" />
		                <VisualState x:Name="Unfocused" />
		              </VisualStateGroup>
		            </VisualStateManager.VisualStateGroups>
		            <TextBlock x:Name="Mark" Text="( )" Foreground="{TemplateBinding Foreground}" Margin="0,0,8,0" />
		            <ContentPresenter Content="{TemplateBinding Content}" Foreground="{TemplateBinding Foreground}" />
		          </StackPanel>
		        </ControlTemplate>
		      </Setter.Value>
		    </Setter>
		  </Style>

		  <Style TargetType="ToggleSwitch">
		    <Setter Property="Foreground" Value="{{Text}}" />
		    <Setter Property="UseSystemFocusVisuals" Value="False" />
		    <Setter Property="MinWidth" Value="0" />
		    <Setter Property="Template">
		      <Setter.Value>
		        <ControlTemplate TargetType="ToggleSwitch">
		          <StackPanel x:Name="Root" Orientation="Horizontal" Height="16" Background="Transparent">
		            <VisualStateManager.VisualStateGroups>
		              <VisualStateGroup x:Name="ToggleStates">
		                <VisualState x:Name="Dragging" />
		                <VisualState x:Name="Off" />
		                <VisualState x:Name="On">
		                  <VisualState.Setters>
		                    <Setter Target="Mark.Text" Value="[ on]" />
		                    <Setter Target="Mark.Foreground" Value="{{Pressed}}" />
		                  </VisualState.Setters>
		                </VisualState>
		              </VisualStateGroup>
		              <VisualStateGroup x:Name="FocusStates">
		                <VisualState x:Name="Focused">
		                  <VisualState.Setters><Setter Target="Root.Background" Value="{{Focus}}" /></VisualState.Setters>
		                </VisualState>
		                <VisualState x:Name="PointerFocused" />
		                <VisualState x:Name="Unfocused" />
		              </VisualStateGroup>
		            </VisualStateManager.VisualStateGroups>
		            <TextBlock x:Name="Mark" Text="[off]" Foreground="{{Dim}}" Margin="0,0,8,0" />
		            <ContentPresenter Content="{TemplateBinding Header}" Foreground="{TemplateBinding Foreground}" />
		          </StackPanel>
		        </ControlTemplate>
		      </Setter.Value>
		    </Setter>
		  </Style>

		  <!-- ProgressBar keeps its Fluent template (it sizes its own indicator); the hairline track becomes one row. -->
		  <Style TargetType="ProgressBar">
		    <Setter Property="MinHeight" Value="16" />
		    <Setter Property="Height" Value="16" />
		  </Style>
		  <x:Double x:Key="ProgressBarMinHeight">16</x:Double>
		  <x:Double x:Key="ProgressBarTrackHeight">16</x:Double>
		  <CornerRadius x:Key="ProgressBarCornerRadius">0</CornerRadius>
		  <CornerRadius x:Key="ProgressBarTrackCornerRadius">0</CornerRadius>
		  <SolidColorBrush x:Key="ProgressBarBackground" Color="{{Surface}}" />
		  <SolidColorBrush x:Key="ProgressBarForeground" Color="{{Pressed}}" />

		  <!-- A slider is a bar: the part up to the value is coloured, the thumb is one bright cell. Arrow keys move it. -->
		  <Style TargetType="Slider">
		    <Setter Property="Foreground" Value="{{Pressed}}" />
		    <Setter Property="Background" Value="{{Surface}}" />
		    <Setter Property="UseSystemFocusVisuals" Value="False" />
		    <Setter Property="Template">
		      <Setter.Value>
		        <ControlTemplate TargetType="Slider">
		          <Grid x:Name="SliderContainer" Background="Transparent" Height="16">
		            <VisualStateManager.VisualStateGroups>
		              <VisualStateGroup x:Name="FocusStates">
		                <VisualState x:Name="Focused">
		                  <VisualState.Setters><Setter Target="HorizontalDecreaseRect.Fill" Value="{{Focus}}" /></VisualState.Setters>
		                </VisualState>
		                <VisualState x:Name="Unfocused" />
		              </VisualStateGroup>
		            </VisualStateManager.VisualStateGroups>
		            <Grid x:Name="HorizontalTemplate">
		              <Grid.ColumnDefinitions>
		                <ColumnDefinition Width="Auto" />
		                <ColumnDefinition Width="Auto" />
		                <ColumnDefinition Width="*" />
		              </Grid.ColumnDefinitions>
		              <Rectangle x:Name="HorizontalTrackRect" Fill="{TemplateBinding Background}" Grid.ColumnSpan="3" />
		              <Rectangle x:Name="HorizontalDecreaseRect" Fill="{TemplateBinding Foreground}" />
		              <Thumb x:Name="HorizontalThumb" Grid.Column="1" Width="8" Height="16">
		                <Thumb.Template>
		                  <ControlTemplate TargetType="Thumb"><Border Background="{{Text}}" /></ControlTemplate>
		                </Thumb.Template>
		              </Thumb>
		            </Grid>
		          </Grid>
		        </ControlTemplate>
		      </Setter.Value>
		    </Setter>
		  </Style>

		  <!-- These keep their Fluent templates too; they only lose the padding and height meant for a finger or a mouse, so a
		       row of a list, a drop-down or a menu is one line of text. -->
		  <Style TargetType="ComboBox">
		    <Setter Property="Background" Value="{{Surface}}" />
		    <Setter Property="BorderThickness" Value="0" />
		    <Setter Property="Padding" Value="8,0,0,0" />
		    <Setter Property="MinHeight" Value="16" />
		    <Setter Property="UseSystemFocusVisuals" Value="False" />
		  </Style>
		  <Style TargetType="ComboBoxItem"><Setter Property="MinHeight" Value="16" /><Setter Property="Padding" Value="8,0" /></Style>
		  <Style TargetType="ListViewItem"><Setter Property="MinHeight" Value="16" /><Setter Property="Padding" Value="8,0" /></Style>
		  <Style TargetType="MenuFlyoutItem"><Setter Property="MinHeight" Value="16" /><Setter Property="Padding" Value="8,0" /></Style>
		  <Style TargetType="MenuFlyoutPresenter"><Setter Property="Padding" Value="0,16" /></Style>
		  <Style TargetType="ToggleButton">
		    <Setter Property="Background" Value="{{Surface}}" />
		    <Setter Property="BorderThickness" Value="0" />
		    <Setter Property="Padding" Value="16,0" />
		    <Setter Property="MinHeight" Value="16" />
		    <Setter Property="UseSystemFocusVisuals" Value="False" />
		  </Style>
		  <x:Double x:Key="ComboBoxMinHeight">16</x:Double>
		  <x:Double x:Key="ListViewItemMinHeight">16</x:Double>
		  <x:Double x:Key="ComboBoxItemMinHeightThemeSize">16</x:Double>
		  <Thickness x:Key="ComboBoxDropdownContentMargin">0,16</Thickness>
		  <Thickness x:Key="MenuFlyoutItemThemePadding">8,0</Thickness>
		  <Thickness x:Key="MenuFlyoutItemMargin">0</Thickness>
		  <Thickness x:Key="MenuFlyoutItemThemePaddingNarrow">8,0</Thickness>
		  <Thickness x:Key="ComboBoxItemMargin">0</Thickness>
		  <Thickness x:Key="ListViewItemMargin">0</Thickness>
		  <Thickness x:Key="ComboBoxItemThemePadding">8,0</Thickness>
		  <SolidColorBrush x:Key="ComboBoxBackgroundFocused" Color="#FF3E3460" />
		  <SolidColorBrush x:Key="ToggleButtonBackgroundChecked" Color="{{Focus}}" />
		  <SolidColorBrush x:Key="ToggleButtonBackgroundCheckedPointerOver" Color="{{Focus}}" />

		  <!-- TextBox keeps its Fluent template (it has many parts); only its metrics and colours change. -->
		  <Style TargetType="TextBox">
		    <Setter Property="Background" Value="{{Surface}}" />
		    <Setter Property="Foreground" Value="{{Text}}" />
		    <Setter Property="BorderThickness" Value="0" />
		    <Setter Property="Padding" Value="8,0" />
		    <Setter Property="MinHeight" Value="16" />
		    <Setter Property="UseSystemFocusVisuals" Value="False" />
		  </Style>
		  <SolidColorBrush x:Key="TextControlBackgroundPointerOver" Color="{{Surface}}" />
		  <SolidColorBrush x:Key="TextControlBackgroundFocused" Color="#FF3E3460" />
		  <SolidColorBrush x:Key="TextControlForegroundFocused" Color="{{Text}}" />
		  <SolidColorBrush x:Key="TextControlPlaceholderForeground" Color="{{Dim}}" />
		  <SolidColorBrush x:Key="TextControlPlaceholderForegroundFocused" Color="{{Dim}}" />
		  <Thickness x:Key="TextControlBorderThemeThicknessFocused">0</Thickness>
		  <x:Double x:Key="TextControlThemeMinHeight">16</x:Double>
		  <Thickness x:Key="TextControlThemePadding">8,0,8,0</Thickness>
		</ResourceDictionary>
		""";

	private static bool _applied;

	/// <summary>
	/// Adds the console styles as the last merged dictionary, so they override Fluent's. The app's own
	/// dictionary outranks every merged one, so a style the app defines itself still wins.
	/// </summary>
	public static void Apply(Application app)
	{
		if (_applied) return;
		_applied = true;
		app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(Xaml));
	}
}
