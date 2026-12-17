using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using IoTHttp = Ping9719.IoT.Communication.HttpClient;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// HTTP 客户端调试
    /// </summary>
    public partial class CommHttpViewModel : ViewModelBase
    {
        [ObservableProperty]
        public partial string Url { get; set; } = "http://127.0.0.1:8080/";

        [ObservableProperty]
        public partial string Method { get; set; } = "GET";

        [ObservableProperty]
        public partial string Body { get; set; } = string.Empty;

        [ObservableProperty]
        public partial int TimeOut { get; set; } = 8000;

        [ObservableProperty]
        public partial bool IsBusy { get; set; }

        [ObservableProperty]
        public partial string ResultText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ElapsedText { get; set; } = string.Empty;

        public List<string> MethodItems { get; } = new() { "GET", "POST" };

        public async void Send()
        {
            if (IsBusy)
                return;
            if (string.IsNullOrWhiteSpace(Url))
            {
                WindowNotification.Info(Loc.T("请输入Url。"));
                return;
            }

            IsBusy = true;
            try
            {
                var http = new IoTHttp(TimeOut);
                IoTResult<string> r;
                if (Method == "GET")
                {
                    r = await Task.Run(() => http.Get<string>(Url.Trim()));
                }
                else
                {
                    var content = new System.Net.Http.StringContent(Body ?? "", Encoding.UTF8, "application/json");
                    r = await Task.Run(() => http.Send<string>(System.Net.Http.HttpMethod.Post, Url.Trim(), null, null, content));
                }

                ResultText = r.IsSucceed ? (r.Value ?? "(空响应)") : r.ErrorText;
                ElapsedText = r.TimeConsuming.HasValue ? $"{r.TimeConsuming.Value.TotalMilliseconds:F0} ms" : "";
                TextBoxLog.AddLog($"[{Method}][{Url}] => {(r.IsSucceed ? "成功" : r.ErrorText)}", "comm-http", tag: LogsType.Api);
            }
            catch (Exception ex)
            {
                ResultText = ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
