Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()

$form = New-Object Windows.Forms.Form
$form.Text = 'Найди пару'
$form.ClientSize = New-Object Drawing.Size(480,560)
$form.FormBorderStyle = 'FixedSingle'
$form.MaximizeBox = $false
$form.StartPosition = 'CenterScreen'
$form.BackColor = [Drawing.Color]::FromArgb(22,31,45)
$form.ForeColor = [Drawing.Color]::White
$form.Font = New-Object Drawing.Font('Segoe UI',11)

function New-Label($text,$x,$y,$width,$height) {
    $label = New-Object Windows.Forms.Label
    $label.Text = $text
    $label.SetBounds($x,$y,$width,$height)
    $form.Controls.Add($label)
    return $label
}
$title = New-Label 'Найди пару' 24 15 425 48
$title.Font = New-Object Drawing.Font('Segoe UI',25,[Drawing.FontStyle]::Bold)
$timeLabel = New-Label 'Время  0,0 с' 26 72 190 28
$recordLabel = New-Label '' 222 72 236 28
$status = New-Label 'Нажмите «Начать игру».' 26 111 430 28
$cards = @()
$back = [Drawing.Color]::FromArgb(46,64,86)
$front = [Drawing.Color]::FromArgb(48,109,136)
$matched = [Drawing.Color]::FromArgb(39,111,90)
for ($i=0; $i -lt 16; $i++) {
    $card = New-Object Windows.Forms.Button
    $card.SetBounds((24 + 110*($i%4)),(151 + 78*[math]::Floor($i/4)),102,70)
    $card.FlatStyle = 'Flat'
    $card.FlatAppearance.BorderSize = 0
    $card.BackColor = $back
    $card.Text = '?'
    $card.Font = New-Object Drawing.Font('Segoe UI Symbol',22)
    $card.Add_Click({ Select-Card $this })
    $form.Controls.Add($card)
    $cards += $card
}
$start = New-Object Windows.Forms.Button
$start.SetBounds(24,480,432,52)
$start.Text = 'Начать игру'
$start.FlatStyle = 'Flat'
$start.BackColor = [Drawing.Color]::FromArgb(151,225,204)
$start.ForeColor = $form.BackColor
$form.Controls.Add($start)
$watch = New-Object Diagnostics.Stopwatch
$ticker = New-Object Windows.Forms.Timer
$ticker.Interval = 80
$delay = New-Object Windows.Forms.Timer
$delay.Interval = 850
$recordFile = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'FindPairGame\record.txt'
$best = 0L
try {
    $saved = [IO.File]::ReadAllText($recordFile)
    [void][long]::TryParse($saved,[ref]$best)
} catch {}
function Format-Time($ms) {
    return ('{0:N1} с' -f ($ms/1000))
}
function Show-Record {
    $recordLabel.Text = if ($best -gt 0) { 'Рекорд  ' + (Format-Time $best) } else { 'Рекорд  —' }
}
Show-Record
function Start-Game {
    $delay.Stop()
    $script:first = $null
    $script:second = $null
    $script:pairs = 0
    $symbols = @('★','☀','♫','♥','◆','☂','✿','☾')
    $deck = ($symbols + $symbols) | Get-Random -Count 16
    for ($i=0; $i -lt $cards.Count; $i++) {
        $cards[$i].Tag = $deck[$i]
        $cards[$i].Text = '?'
        $cards[$i].BackColor = $back
    }
    $status.Text = 'Откройте две карточки.'
    $start.Text = 'Начать заново'
    $timeLabel.Text = 'Время  ' + (Format-Time 0)
    $watch.Restart()
    $ticker.Start()
}
function Select-Card($card) {
    if (!$watch.IsRunning -or $delay.Enabled -or $card.Text -ne '?') { return }
    $card.Text = $card.Tag
    $card.BackColor = $front
    if (!$first) { $script:first = $card; return }
    if ($first.Tag -ne $card.Tag) {
        $script:second = $card
        $delay.Start()
        return
    }
    $first.BackColor = $matched
    $card.BackColor = $matched
    $script:first = $null
    $script:pairs++
    $status.Text = "Найдено пар: $pairs из 8"
    if ($pairs -lt 8) { return }
    $watch.Stop()
    $ticker.Stop()
    $elapsed = $watch.ElapsedMilliseconds
    $timeLabel.Text = 'Время  ' + (Format-Time $elapsed)
    $status.Text = 'Все пары найдены!'
    if ($best -le 0 -or $elapsed -lt $best) {
        $script:best = $elapsed
        Show-Record
        try {
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($recordFile))
            [IO.File]::WriteAllText($recordFile,[string]$best)
            $status.Text = 'Все пары найдены! Новый рекорд.'
        } catch { $status.Text = 'Победа! Сохранить рекорд не удалось.' }
    }
    $start.Text = 'Сыграть ещё'
}
$delay.Add_Tick({
    $delay.Stop()
    foreach ($card in @($first,$second)) {
        $card.Text = '?'
        $card.BackColor = $back
    }
    $script:first = $null
    $script:second = $null
})
$ticker.Add_Tick({ $timeLabel.Text = 'Время  ' + (Format-Time $watch.ElapsedMilliseconds) })
$start.Add_Click({ Start-Game })
try { [void]$form.ShowDialog() } finally {
    $delay.Dispose()
    $ticker.Dispose()
    $form.Dispose()
}
