Imports System
Imports System.Collections.Generic
Imports System.Text
Imports System.Text.RegularExpressions

Public Class Cue
    Public Property Index As Integer
    Public Property StartMs As Long
    Public Property EndMs As Long
    Public Property Text As String = ""
    Public ReadOnly Property DurationMs As Long
        Get
            Return EndMs - StartMs
        End Get
    End Property
End Class

Public Module SubtitleCore
    Public Function ParseTimestamp(s As String) As Long
        Dim m = Regex.Match(If(s, "").Trim(), "^(?:(\d+):)?(\d{1,2}):(\d{1,2})[,.](\d{1,3})$")
        If Not m.Success Then Throw New FormatException("時刻の形式が不正です: " & s)
        Dim h = If(m.Groups(1).Success, Long.Parse(m.Groups(1).Value), 0L)
        Dim min = Long.Parse(m.Groups(2).Value)
        Dim sec = Long.Parse(m.Groups(3).Value)
        Dim ms = Long.Parse(m.Groups(4).Value.PadRight(3, "0"c))
        Return ((h * 60 + min) * 60 + sec) * 1000 + ms
    End Function

    Public Function FormatSrtTime(ms As Long) As String
        Return FormatTime(ms, ","c)
    End Function

    Public Function FormatVttTime(ms As Long) As String
        Return FormatTime(ms, "."c)
    End Function

    Private Function FormatTime(ms As Long, sep As Char) As String
        Dim v = Math.Max(0L, ms)
        Dim h = v \ 3600000 : v -= h * 3600000
        Dim min = v \ 60000 : v -= min * 60000
        Dim sec = v \ 1000 : Dim m = v - sec * 1000
        Return h.ToString("00") & ":" & min.ToString("00") & ":" & sec.ToString("00") & sep & m.ToString("000")
    End Function

    Public Function IsVtt(text As String) As Boolean
        Return If(text, "").TrimStart().StartsWith("WEBVTT", StringComparison.OrdinalIgnoreCase)
    End Function

    Public Function Parse(text As String) As List(Of Cue)
        Dim cues As New List(Of Cue)()
        Dim normalized = If(text, "").Replace(vbCrLf, vbLf).Replace(vbCr, vbLf)
        Dim blocks = Regex.Split(normalized, "\n\s*\n")
        For Each block In blocks
            Dim lines = New List(Of String)(block.Split({vbLf}, StringSplitOptions.None))
            Dim timeLine = -1
            For i = 0 To lines.Count - 1
                If lines(i).Contains("-->") Then timeLine = i : Exit For
            Next
            If timeLine < 0 Then Continue For
            Dim parts = lines(timeLine).Split({"-->"}, StringSplitOptions.None)
            If parts.Length <> 2 Then Continue For
            Dim endPart = parts(1).Trim().Split({" "c, ChrW(9)}, StringSplitOptions.RemoveEmptyEntries)
            Dim cue As New Cue With {
                .Index = cues.Count + 1,
                .StartMs = ParseTimestamp(parts(0)),
                .EndMs = ParseTimestamp(endPart(0)),
                .Text = String.Join(vbLf, lines.GetRange(timeLine + 1, lines.Count - timeLine - 1)).Trim()}
            cues.Add(cue)
        Next
        Return cues
    End Function

    Public Function ToSrt(cues As List(Of Cue)) As String
        Dim sb As New StringBuilder()
        For i = 0 To cues.Count - 1
            sb.AppendLine((i + 1).ToString())
            sb.AppendLine(FormatSrtTime(cues(i).StartMs) & " --> " & FormatSrtTime(cues(i).EndMs))
            sb.AppendLine(cues(i).Text.Replace(vbLf, vbCrLf))
            sb.AppendLine()
        Next
        Return sb.ToString()
    End Function

    Public Function ToVtt(cues As List(Of Cue)) As String
        Dim sb As New StringBuilder()
        sb.AppendLine("WEBVTT")
        sb.AppendLine()
        For Each cue In cues
            sb.AppendLine(FormatVttTime(cue.StartMs) & " --> " & FormatVttTime(cue.EndMs))
            sb.AppendLine(cue.Text.Replace(vbLf, vbCrLf))
            sb.AppendLine()
        Next
        Return sb.ToString()
    End Function

    Public Function CloneCues(cues As List(Of Cue)) As List(Of Cue)
        Dim list As New List(Of Cue)()
        For Each c In cues
            list.Add(New Cue With {.Index = c.Index, .StartMs = c.StartMs, .EndMs = c.EndMs, .Text = c.Text})
        Next
        Return list
    End Function

    Public Function Shift(cues As List(Of Cue), shiftMs As Long) As List(Of Cue)
        Dim list = CloneCues(cues)
        For Each c In list
            c.StartMs = Math.Max(0L, c.StartMs + shiftMs)
            c.EndMs = Math.Max(c.StartMs, c.EndMs + shiftMs)
        Next
        Return list
    End Function

    Public Function Check(cues As List(Of Cue)) As List(Of String)
        Dim issues As New List(Of String)()
        For i = 0 To cues.Count - 1
            Dim c = cues(i)
            Dim label = "#" & (i + 1).ToString() & " " & FormatSrtTime(c.StartMs)
            If c.DurationMs <= 0 Then issues.Add(label & ": 表示時間が0以下です")
            If c.DurationMs > 0 AndAlso c.DurationMs < 800 Then issues.Add(label & ": 表示時間が短すぎます(" & c.DurationMs.ToString() & "ms)")
            If c.DurationMs > 7000 Then issues.Add(label & ": 表示時間が長すぎます(" & c.DurationMs.ToString() & "ms)")
            If c.DurationMs > 0 Then
                Dim chars = c.Text.Replace(vbLf, "").Replace(" ", "").Length
                Dim cps = chars * 1000.0 / c.DurationMs
                If cps > 20 Then issues.Add(label & ": 文字速度が速すぎます(" & cps.ToString("0.0") & "文字/秒)")
            End If
            If i + 1 < cues.Count Then
                If cues(i + 1).StartMs < c.StartMs Then issues.Add(label & ": 開始時刻の順序が逆転しています")
                If cues(i + 1).StartMs < c.EndMs Then issues.Add(label & ": 次の字幕と重なっています")
            End If
            If String.IsNullOrWhiteSpace(c.Text) Then issues.Add(label & ": 本文が空です")
        Next
        Return issues
    End Function
End Module
