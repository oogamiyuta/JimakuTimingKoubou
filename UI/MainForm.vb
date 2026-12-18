Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Text
Imports System.Windows.Forms

Public Class MainFormBase
    Inherits Form

    Protected ReadOnly FileBox As New TextBox()
    Protected ReadOnly ShiftBox As New NumericUpDown()
    Protected ReadOnly LogBox As New TextBox()
    Protected ReadOnly StatusLabel As New Label()
    Protected Property Cues As New List(Of Cue)()
    Protected Property IsVttFile As Boolean = False

    Public Sub New()
        Text = "字幕タイミング工房(無料版)"
        Size = New Size(980, 720)
        MinimumSize = New Size(760, 560)
        StartPosition = FormStartPosition.CenterScreen
        Font = New Font("Yu Gothic UI", 10.0F)
        BuildLayout()
        AddHouseAd()
    End Sub

    Protected Overridable Sub AddHouseAd()
        Dim items = HouseAds.CommonItems()
        items.Insert(0, New HouseAdItem("字幕タイミング工房 有料版: FPS倍率補正・区間ずれ補正・重なり自動修正・一括補正・CSVレポート(BOOTHで見る)",
                                        "https://yuta-vtuber.booth.pm/"))
        Controls.Add(New HouseAdBanner(items))
    End Sub

    Private Sub BuildLayout()
        Dim title As New Label With {.Text = "SRT/VTT字幕のずれ補正と表示時間点検(元ファイルは変更しません)",
            .Dock = DockStyle.Top, .Height = 34, .Font = New Font("Yu Gothic UI", 13.0F, FontStyle.Bold)}
        Dim filePanel As New Panel With {.Dock = DockStyle.Top, .Height = 38}
        FileBox.Dock = DockStyle.Fill
        Dim btnOpen As New Button With {.Text = "字幕ファイルを開く", .Dock = DockStyle.Right, .Width = 180}
        AddHandler btnOpen.Click, AddressOf OnOpen
        filePanel.Controls.Add(FileBox)
        filePanel.Controls.Add(btnOpen)
        filePanel.Controls.Add(New Label With {.Text = "字幕ファイル", .Dock = DockStyle.Left, .Width = 120,
            .TextAlign = ContentAlignment.MiddleLeft})

        Dim btnPanel As New FlowLayoutPanel With {.Dock = DockStyle.Top, .Height = 48}
        btnPanel.Controls.Add(New Label With {.Text = "ずれ補正(ms、+で遅らせる):", .AutoSize = True,
            .Margin = New Padding(6, 12, 2, 4)})
        ShiftBox.Minimum = -3600000 : ShiftBox.Maximum = 3600000 : ShiftBox.Increment = 100
        ShiftBox.Width = 120 : ShiftBox.Height = 36
        btnPanel.Controls.Add(ShiftBox)
        Dim btnShift As New Button With {.Text = "補正プレビュー", .Width = 150, .Height = 36}
        AddHandler btnShift.Click, Sub(s, e) ShowPreview(SubtitleCore.Shift(Cues, CLng(ShiftBox.Value)), "ずれ補正プレビュー")
        Dim btnCheck As New Button With {.Text = "表示時間点検", .Width = 150, .Height = 36}
        AddHandler btnCheck.Click, Sub(s, e) RunCheck(Cues)
        Dim btnSave As New Button With {.Text = "別名で保存", .Width = 130, .Height = 36}
        AddHandler btnSave.Click, AddressOf OnSave
        btnPanel.Controls.AddRange({btnShift, btnCheck, btnSave})
        AddExtraButtons(btnPanel)

        LogBox.Multiline = True
        LogBox.Dock = DockStyle.Fill
        LogBox.ScrollBars = ScrollBars.Both
        LogBox.WordWrap = False
        LogBox.ReadOnly = True
        LogBox.Font = New Font("Consolas", 10.0F)
        StatusLabel.Dock = DockStyle.Bottom
        StatusLabel.Height = 30
        Controls.Add(LogBox)
        Controls.Add(StatusLabel)
        Controls.Add(btnPanel)
        Controls.Add(filePanel)
        Controls.Add(title)
    End Sub

    Protected Overridable Sub AddExtraButtons(panel As FlowLayoutPanel)
    End Sub

    Private Sub OnOpen(sender As Object, e As EventArgs)
        Using dlg As New OpenFileDialog With {.Filter = "字幕 (*.srt;*.vtt)|*.srt;*.vtt"}
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            LoadFile(dlg.FileName)
        End Using
    End Sub

    Protected Sub LoadFile(path As String)
        Try
            Dim text = File.ReadAllText(path, Encoding.UTF8)
            IsVttFile = SubtitleCore.IsVtt(text)
            Cues = SubtitleCore.Parse(text)
            FileBox.Text = path
            ShowPreview(Cues, "読み込み結果")
            StatusLabel.Text = Cues.Count.ToString() & "件の字幕を読み込みました。"
        Catch ex As Exception
            StatusLabel.Text = ex.Message
        End Try
    End Sub

    Protected Sub ShowPreview(cues As List(Of Cue), caption As String)
        Dim sb As New StringBuilder()
        sb.AppendLine(caption & ": " & cues.Count.ToString() & "件")
        For i = 0 To Math.Min(cues.Count, 200) - 1
            sb.AppendLine("#" & (i + 1).ToString() & " " & SubtitleCore.FormatSrtTime(cues(i).StartMs) &
                          " --> " & SubtitleCore.FormatSrtTime(cues(i).EndMs) &
                          " (" & cues(i).DurationMs.ToString() & "ms) " & cues(i).Text.Replace(vbLf, " / "))
        Next
        If cues.Count > 200 Then sb.AppendLine("…(以下省略)")
        LogBox.Text = sb.ToString()
    End Sub

    Protected Sub RunCheck(cues As List(Of Cue))
        Dim issues = SubtitleCore.Check(cues)
        If issues.Count = 0 Then
            LogBox.Text = "表示時間点検OK: 問題は見つかりませんでした(" & cues.Count.ToString() & "件)。"
            StatusLabel.Text = "点検OK"
        Else
            LogBox.Text = "表示時間点検: " & issues.Count.ToString() & "件の問題" & vbCrLf &
                          String.Join(vbCrLf, issues)
            StatusLabel.Text = "問題 " & issues.Count.ToString() & "件"
        End If
    End Sub

    Private Sub OnSave(sender As Object, e As EventArgs)
        If Cues.Count = 0 Then StatusLabel.Text = "先に字幕ファイルを開いてください。" : Return
        Dim shifted = SubtitleCore.Shift(Cues, CLng(ShiftBox.Value))
        Using dlg As New SaveFileDialog With {
                .Filter = If(IsVttFile, "VTT (*.vtt)|*.vtt", "SRT (*.srt)|*.srt"),
                .FileName = Path.GetFileNameWithoutExtension(FileBox.Text) & "_shifted" & Path.GetExtension(FileBox.Text)}
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            If String.Equals(Path.GetFullPath(dlg.FileName), Path.GetFullPath(FileBox.Text), StringComparison.OrdinalIgnoreCase) Then
                StatusLabel.Text = "元ファイルへの上書きはできません。別名にしてください。"
                Return
            End If
            File.WriteAllText(dlg.FileName, If(IsVttFile, SubtitleCore.ToVtt(shifted), SubtitleCore.ToSrt(shifted)), New UTF8Encoding(False))
            StatusLabel.Text = "別名で保存しました。"
        End Using
    End Sub

    Public Overridable Sub LoadDemo()
        FileBox.Text = "(ダミー) sample.srt"
        ShiftBox.Value = 1500
        Cues = SubtitleCore.Parse(
            "1" & vbCrLf & "00:00:01,000 --> 00:00:03,000" & vbCrLf & "こんにちは、ダミー字幕です" & vbCrLf & vbCrLf &
            "2" & vbCrLf & "00:00:03,500 --> 00:00:05,500" & vbCrLf & "ずれ補正と表示時間点検ができます" & vbCrLf & vbCrLf &
            "3" & vbCrLf & "00:01:00,000 --> 00:01:02,000" & vbCrLf & "1分地点の字幕" & vbCrLf)
        ShowPreview(SubtitleCore.Shift(Cues, 1500), "ずれ補正プレビュー(+1500ms、ダミーデータ)")
        StatusLabel.Text = "3件の字幕(ダミーデータ表示中)"
    End Sub
End Class
