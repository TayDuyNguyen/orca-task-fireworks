param([ValidateSet('pick','focus','notice')][string]$Action)
$ErrorActionPreference = 'Stop'
[Console]::InputEncoding = New-Object System.Text.UTF8Encoding($false)
if ($Action -ne 'pick') { $data = ConvertFrom-Json -InputObject ([Console]::In.ReadToEnd()) }

if ($Action -eq 'focus') {
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $automation = [Windows.Automation.AutomationElement]
    $scope = [Windows.Automation.TreeScope]::Descendants
    $condition = [Windows.Automation.PropertyCondition]::new(
        $automation::NameProperty, "$($data.title) Close tab $($data.title)")
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    do {
        foreach ($app in Get-Process Orca -ErrorAction SilentlyContinue) {
            if ($app.MainWindowHandle -eq 0) { continue }
            $root = $automation::FromHandle($app.MainWindowHandle)
            $tabs = $root.FindAll($scope, $condition)
            if ($tabs.Count -ne 1) { continue }
            $invoke = $tabs[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)
            $invoke.Invoke()
            [Console]::WriteLine('opened')
            return
        }
        Start-Sleep -Milliseconds 120
    } while ([DateTime]::UtcNow -lt $deadline)
    return
}

Add-Type -AssemblyName PresentationFramework, WindowsBase, System.Windows.Forms
if ($Action -eq 'notice') {
    [void][Windows.MessageBox]::Show($data.message, 'Task Fireworks')
    return
}

# Persistent host: assemblies load once, then each stdin line is a request.
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
[void][Windows.Markup.XamlReader]
while (($request = [Console]::In.ReadLine()) -ne $null) {
if (!$request.Trim()) { continue }
$warm = $request -eq 'warm'
$data = if ($warm) { @() } else { ConvertFrom-Json -InputObject $request }
$window = [Windows.Window]::new()
$window.Title = 'Completed chats'
$window.WindowStyle = 'None'
$window.ResizeMode = 'NoResize'
$window.ShowInTaskbar = $false
$window.SizeToContent = 'Height'
$window.Width = 390
$window.AllowsTransparency = $true
$window.Background = 'Transparent'
$light = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' -ErrorAction SilentlyContinue).AppsUseLightTheme -eq 1
$palette = if ($light) {
    @{ shell='#F7F7F8'; border='#DADDE2'; text='#20232A'; muted='#626873'; card='#FFFFFF'; hover='#F0F2F5'; selected='#E8EFFA'; accent='#4A75B5'; button='#ECEFF3'; thumb='#ADB3BD' }
} else {
    @{ shell='#1B1D23'; border='#373B45'; text='#F1F2F4'; muted='#A4AAB5'; card='#24272F'; hover='#2D313B'; selected='#303B4C'; accent='#87A9D8'; button='#30343E'; thumb='#606774' }
}
$window.Foreground = $palette.text
$window.Topmost = $true
if ($warm) { $window.WindowStartupLocation = 'Manual'; $window.Left = -20000; $window.Top = -20000 }
$layout = [Windows.Controls.StackPanel]::new()
$layout.Margin = '12'
$shell = [Windows.Controls.Border]::new()
$shell.Background = $palette.shell
$shell.BorderBrush = $palette.border
$shell.BorderThickness = '1'
$shell.CornerRadius = '10'
$bar = [Windows.Controls.DockPanel]::new()
$clear = [Windows.Controls.Button]::new()
$clear.Content = 'Clear all'
$clear.Template = [Windows.Markup.XamlReader]::Parse(@"
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
  <Border x:Name="box" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="$($palette.button)" CornerRadius="6" Padding="{TemplateBinding Padding}">
    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="box" Property="Background" Value="$($palette.hover)"/></Trigger>
    <Trigger Property="IsPressed" Value="True"><Setter TargetName="box" Property="Background" Value="$($palette.selected)"/></Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>
"@)
$clear.Foreground = $palette.text
$clear.BorderThickness = 0
$clear.Padding = '9,4'
$clear.Cursor = 'Hand'
$clear.VerticalAlignment = 'Top'
[Windows.Controls.DockPanel]::SetDock($clear,'Right')
[void]$bar.Children.Add($clear)
$heading = [Windows.Controls.TextBlock]::new()
$heading.Text = 'Completed chats'
$heading.FontSize = 16
$heading.FontWeight = 'SemiBold'
$heading.Margin = '4,2,4,12'
[void]$bar.Children.Add($heading)
[void]$layout.Children.Add($bar)
$list = [Windows.Controls.ListBox]::new()
$list.MaxHeight = 420
$list.Background = 'Transparent'
$list.BorderThickness = 0
$list.Foreground = $palette.text
[Windows.Controls.ScrollViewer]::SetHorizontalScrollBarVisibility($list,'Disabled')
[Windows.Controls.ScrollViewer]::SetVerticalScrollBarVisibility($list,'Auto')
$scrollStyle = [Windows.Markup.XamlReader]::Parse(@"
<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="{x:Type ScrollBar}">
  <Setter Property="Width" Value="8"/>
  <Setter Property="Background" Value="Transparent"/>
  <Setter Property="Template">
    <Setter.Value>
      <ControlTemplate TargetType="{x:Type ScrollBar}">
        <Grid Background="Transparent" Margin="1,2">
          <Track x:Name="PART_Track" IsDirectionReversed="True">
            <Track.Thumb>
              <Thumb>
                <Thumb.Template>
                  <ControlTemplate TargetType="Thumb">
                    <Border x:Name="thumb" Background="$($palette.thumb)" CornerRadius="3" Margin="1,0" Opacity="0.7"/>
                    <ControlTemplate.Triggers>
                      <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="thumb" Property="Opacity" Value="1"/></Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
          </Track>
        </Grid>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
"@)
$list.Resources.Add([Windows.Controls.Primitives.ScrollBar], $scrollStyle)
$itemTemplate = [Windows.Markup.XamlReader]::Parse(@"
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ListBoxItem">
  <Border x:Name="card" Background="$($palette.card)" BorderBrush="$($palette.border)" BorderThickness="1" CornerRadius="7" Padding="11,8">
    <ContentPresenter HorizontalAlignment="Stretch"/>
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="card" Property="Background" Value="$($palette.hover)"/></Trigger>
    <Trigger Property="IsSelected" Value="True"><Setter TargetName="card" Property="Background" Value="$($palette.selected)"/><Setter TargetName="card" Property="BorderBrush" Value="$($palette.accent)"/></Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>
"@)
foreach ($chat in $data) {
    $item = [Windows.Controls.ListBoxItem]::new()
    $item.Tag = $chat.id
    $item.Margin = '0,0,4,6'
    $item.Template = $itemTemplate
    $item.Cursor = 'Hand'
    $item.ToolTip = 'Drag right to dismiss'
    $item.HorizontalContentAlignment = 'Stretch'
    $row = [Windows.Controls.StackPanel]::new()
    $title = [Windows.Controls.TextBlock]::new()
    $title.Text = $chat.title
    $title.Foreground = $palette.text
    $title.TextTrimming = 'CharacterEllipsis'
    $title.ToolTip = $chat.title
    $detail = [Windows.Controls.TextBlock]::new()
    $date = [DateTimeOffset]::FromUnixTimeMilliseconds([long]$chat.time).LocalDateTime
    $detail.Text = "$($chat.workspace)   ·   $($date.ToString('dd/MM HH:mm'))"
    $detail.FontSize = 11
    $detail.Foreground = $palette.muted
    $detail.Margin = '0,3,0,0'
    [void]$row.Children.Add($title)
    [void]$row.Children.Add($detail)
    $item.Content = $row
    [void]$list.Items.Add($item)
}
    $empty = [Windows.Controls.TextBlock]::new()
    $empty.Text = 'No unread notifications.'
    $empty.Margin = '4,4,4,8'
    [void]$layout.Children.Add($empty)
$sync = {
    $heading.Text = "Completed chats  ·  $($list.Items.Count)"
    $empty.Visibility = if ($list.Items.Count) {'Collapsed'} else {'Visible'}
    $clear.Visibility = if ($list.Items.Count) {'Visible'} else {'Collapsed'}
}
& $sync
$clear.Add_Click({
    $ids = @($list.Items | ForEach-Object { $_.Tag })
    [Console]::WriteLine('dismiss ' + (ConvertTo-Json -InputObject $ids -Compress))
    $list.Items.Clear()
    & $sync
    $window.Close()
})
[void]$layout.Children.Add($list)
$shell.Child = $layout
$window.Content = $shell
$choose = {
    if ($list.SelectedItem) {
        $window.Tag = $list.SelectedItem.Tag
        $window.Close()
    }
}
$drag = @{ item = $null; start = $null }
$list.Add_PreviewMouseLeftButtonDown({
    param($sender,$click)
    $drag.item = [Windows.Controls.ItemsControl]::ContainerFromElement($list,$click.OriginalSource)
    $drag.start = $click.GetPosition($list)
})
$list.Add_PreviewMouseMove({
    param($sender,$move)
    if (!$drag.item -or $move.LeftButton -ne 'Pressed') { return }
    $dx = [Math]::Max(0, $move.GetPosition($list).X - $drag.start.X)
    $drag.item.RenderTransform = [Windows.Media.TranslateTransform]::new([Math]::Min(100,$dx),0)
    $drag.item.Opacity = [Math]::Max(0.45, 1 - $dx / 180)
})
$list.Add_PreviewMouseLeftButtonUp({
    param($sender, $click)
    if (!$drag.item) { return }
    $item = $drag.item
    $drag.item = $null
    $delta = $click.GetPosition($list) - $drag.start
    $item.RenderTransform = [Windows.Media.Transform]::Identity
    $item.Opacity = 1
    if ($delta.X -ge 64 -and $delta.X -gt [Math]::Abs($delta.Y)) {
        [Console]::WriteLine('dismiss ' + (ConvertTo-Json -InputObject @($item.Tag) -Compress))
        $list.Items.Remove($item)
        & $sync
        $click.Handled = $true
        return
    }
    if ([Math]::Abs($delta.X) + [Math]::Abs($delta.Y) -gt 12) {return}
    $clicked = [Windows.Controls.ItemsControl]::ContainerFromElement($list, $click.OriginalSource)
    if ($clicked -is [Windows.Controls.ListBoxItem]) { & $choose }
})
$window.Add_PreviewKeyDown({
    param($sender, $keyEvent)
    if ($keyEvent.Key -eq 'Escape') { $window.Close() }
    if ($keyEvent.Key -eq 'Return') { & $choose }
})
$window.Add_ContentRendered({
    if ($warm) { $window.Close(); return }
    $cursor = [Windows.Forms.Cursor]::Position
    $bounds = [Windows.Forms.Screen]::FromPoint($cursor).WorkingArea
    $matrix = [Windows.PresentationSource]::FromVisual($window).CompositionTarget.TransformFromDevice
    $window.Left = [Math]::Max($bounds.Left * $matrix.M11, [Math]::Min($cursor.X * $matrix.M11 - $window.ActualWidth/2, $bounds.Right * $matrix.M11 - $window.ActualWidth))
    $window.Top = [Math]::Max($bounds.Top * $matrix.M22, $cursor.Y * $matrix.M22 - $window.ActualHeight - 10)
    [void]$list.Focus()
    [void][Windows.Input.Mouse]::Capture($window, [Windows.Input.CaptureMode]::SubTree)
})
$outside = [Windows.Input.MouseButtonEventHandler]{
    if ($window.IsVisible) { $window.Close() }
}
$window.AddHandler([Windows.Input.Mouse]::PreviewMouseDownOutsideCapturedElementEvent, $outside)
$window.Add_Closed({ if ([Windows.Input.Mouse]::Captured -eq $window) { [void][Windows.Input.Mouse]::Capture($null) } })
$window.Add_Deactivated({ if ($window.IsVisible) { $window.Close() } })
[void]$window.ShowDialog()
if (!$warm) { [Console]::WriteLine('result ' + (ConvertTo-Json -Compress -InputObject @{id=$window.Tag})) }
}
