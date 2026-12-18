Imports System
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Text
Imports System.Windows.Forms

Public Module Program
    <STAThread>
    Public Function Main(args As String()) As Integer
        Dim selfTestDir As String = Nothing
        Dim screenshotPath As String = Nothing
        Dim i As Integer = 0
        While i < args.Length
            Select Case args(i).ToLowerInvariant()
                Case "--selftest"
                    selfTestDir = If(i + 1 < args.Length AndAlso Not args(i + 1).StartsWith("--"), args(i + 1), "selftest-output")
                    i += 1
                Case "--demo-screenshot"
                    If i + 1 < args.Length Then screenshotPath = args(i + 1)
                    i += 1
            End Select
            i += 1
        End While
        If selfTestDir IsNot Nothing Then Return SelfTestRunner.Run(selfTestDir)
        Application.SetHighDpiMode(HighDpiMode.SystemAware)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        AddHandler Application.ThreadException, Sub(sender, e) HandleCrash(e.Exception)
        AddHandler AppDomain.CurrentDomain.UnhandledException, Sub(sender, e) HandleCrash(TryCast(e.ExceptionObject, Exception))
        If screenshotPath IsNot Nothing Then
            Using form As New MainFormBase()
                form.LoadDemo()
                form.Show()
                Application.DoEvents()
                Using bmp As New Bitmap(form.Width, form.Height)
                    form.DrawToBitmap(bmp, New Rectangle(0, 0, form.Width, form.Height))
                    bmp.Save(screenshotPath, ImageFormat.Png)
                End Using
                form.Close()
            End Using
            Return 0
        End If
        Application.Run(New MainFormBase())
        Return 0
    End Function

    Private Sub HandleCrash(ex As Exception)
        If ex Is Nothing Then Return
        Dim logPath = ""
        Try
            Dim dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JimakuTimingKoubou")
            Directory.CreateDirectory(dir)
            logPath = Path.Combine(dir, "crash.log")
            File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") & " " & ex.ToString() & vbLf & vbLf, New UTF8Encoding(False))
        Catch
            logPath = ""
        End Try
        MessageBox.Show("予期しないエラーが発生しました。" & vbLf & ex.Message & vbLf & vbLf & "クラッシュログ: " & If(logPath = "", "(保存できませんでした)", logPath), "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub
End Module
