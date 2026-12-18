Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text

Public Module SelfTestRunner
    Private _pass As Integer
    Private _fail As Integer
    Private ReadOnly _lines As New List(Of String)()
    Private Sub Check(name As String, condition As Boolean)
        If condition Then
            _pass += 1 : _lines.Add("PASS: " & name)
        Else
            _fail += 1 : _lines.Add("FAIL: " & name)
        End If
    End Sub
    Public Function Run(outDir As String) As Integer
        _pass = 0 : _fail = 0 : _lines.Clear()
        Try
            RunChecks(outDir)
        Catch ex As Exception
            Check("例外なし(" & ex.Message & ")", False)
        End Try
        Directory.CreateDirectory(outDir)
        Dim report = "selftest: " & _pass.ToString() & "/" & (_pass + _fail).ToString() & " passed" & vbLf & String.Join(vbLf, _lines) & vbLf
        File.WriteAllText(Path.Combine(outDir, "selftest-report.txt"), report, New UTF8Encoding(False))
        Console.Write(report)
        Return If(_fail = 0, 0, 1)
    End Function
    Private Const SampleSrt As String =
        "1" & vbCrLf & "00:00:01,000 --> 00:00:03,000" & vbCrLf & "こんにちは、ダミー字幕です" & vbCrLf & vbCrLf &
        "2" & vbCrLf & "00:00:03,500 --> 00:00:05,500" & vbCrLf & "次の行です" & vbCrLf & vbCrLf &
        "3" & vbCrLf & "00:01:00,000 --> 00:01:02,000" & vbCrLf & "1分地点" & vbCrLf
    Private Sub RunChecks(outDir As String)
        Dim cues = SubtitleCore.Parse(SampleSrt)
        Check("SRT解析で3件", cues.Count = 3)
        Check("開始時刻の解析", cues(0).StartMs = 1000)
        Check("終了時刻の解析", cues(0).EndMs = 3000)
        Check("本文の解析", cues(0).Text.Contains("ダミー字幕"))
        Check("時刻書式SRT", SubtitleCore.FormatSrtTime(62000) = "00:01:02,000")
        Check("時刻書式VTT", SubtitleCore.FormatVttTime(62000) = "00:01:02.000")
        Check("時刻解析の往復", SubtitleCore.ParseTimestamp("01:02:03,456") = 3723456)
        Dim shifted = SubtitleCore.Shift(cues, 1500)
        Check("全体を+1.5秒ずらす", shifted(0).StartMs = 2500 AndAlso shifted(0).EndMs = 4500)
        Check("元データを変更しない", cues(0).StartMs = 1000)
        Dim shiftedBack = SubtitleCore.Shift(cues, -5000)
        Check("0未満にしない", shiftedBack(0).StartMs = 0 AndAlso shiftedBack(0).EndMs >= shiftedBack(0).StartMs)
        Dim srtOut = SubtitleCore.ToSrt(shifted)
        Check("SRT出力", srtOut.Contains("00:00:02,500 --> 00:00:04,500"))
        Dim reparsed = SubtitleCore.Parse(srtOut)
        Check("SRT出力の再解析", reparsed.Count = 3 AndAlso reparsed(2).StartMs = 61500)
        Dim vtt = "WEBVTT" & vbLf & vbLf & "00:00:01.000 --> 00:00:03.000" & vbLf & "VTT字幕" & vbLf
        Check("VTT判定", SubtitleCore.IsVtt(vtt))
        Dim vttCues = SubtitleCore.Parse(vtt)
        Check("VTT解析", vttCues.Count = 1 AndAlso vttCues(0).StartMs = 1000)
        Check("VTT出力", SubtitleCore.ToVtt(vttCues).StartsWith("WEBVTT"))
        Check("正常字幕は点検OK", SubtitleCore.Check(cues).Count = 0)
        Dim bad As New List(Of Cue) From {
            New Cue With {.StartMs = 0, .EndMs = 300, .Text = "短い"},
            New Cue With {.StartMs = 200, .EndMs = 10000, .Text = "重なって長すぎる字幕です"},
            New Cue With {.StartMs = 11000, .EndMs = 11500, .Text = "これは文字速度が速すぎる長い長い字幕テキストです"}}
        Dim issues = SubtitleCore.Check(bad)
        Check("短すぎを検出", issues.Exists(Function(s) s.Contains("短すぎ")))
        Check("重なりを検出", issues.Exists(Function(s) s.Contains("重なって")))
        Check("長すぎを検出", issues.Exists(Function(s) s.Contains("長すぎ")))
        Check("文字速度を検出", issues.Exists(Function(s) s.Contains("文字速度")))
        Dim items = HouseAds.CommonItems()
        items.Insert(0, New HouseAdItem("有料版の案内(ダミー)", "https://yuta-vtuber.booth.pm/"))
        Check("自社広告バナーの検証OK", HouseAds.Validate(items).Count = 0)
    End Sub
End Module
