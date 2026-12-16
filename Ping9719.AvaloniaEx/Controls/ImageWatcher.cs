using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.AvaloniaEx
{
    /// <summary>
    /// 图片监视器
    /// </summary>
    public class ImageWatcher : ImageViewer
    {
        public FileSystemWatcher FileWatcher = new FileSystemWatcher();
        public ImageWatcher()
        {
            if (!Design.IsDesignMode)
                FileWatcher.Changed += FileSystemWatcher;

            var aaa = ControlsHelper.GetWindow(this);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            if (IsAutoStart && !Design.IsDesignMode)
                Start();
        }

        //样式继承
        protected override Type StyleKeyOverride => typeof(ImageViewer);

        /// <summary>
        /// 监控的文件或文件夹路径
        /// </summary>
        public string Path { get => GetValue(PathProperty); set => SetValue(PathProperty, value); }
        public static readonly StyledProperty<string> PathProperty = AvaloniaProperty.Register<ImageWatcher, string>(nameof(Path), "");

        /// <summary>
        /// 文件筛选器，默认为"*.jpg"
        /// </summary>
        public string Filter { get => GetValue(FilterProperty); set => SetValue(FilterProperty, value); }
        public static readonly StyledProperty<string> FilterProperty = AvaloniaProperty.Register<ImageWatcher, string>(nameof(Filter), "*.jpg");

        /// <summary>
        /// 是否自动开始监控，在选项卡中控件中需要先切换到该选项卡才会自动开始监控
        /// </summary>
        public bool IsAutoStart { get => GetValue(IsAutoStartProperty); set => SetValue(IsAutoStartProperty, value); }
        public static readonly StyledProperty<bool> IsAutoStartProperty = AvaloniaProperty.Register<ImageWatcher, bool>(nameof(IsAutoStart), false);

        /// <summary>
        /// 是否启动就加载最后一张图片
        /// </summary>
        public bool IsLoadLast { get => GetValue(IsLoadLastProperty); set => SetValue(IsLoadLastProperty, value); }
        public static readonly StyledProperty<bool> IsLoadLastProperty = AvaloniaProperty.Register<ImageWatcher, bool>(nameof(IsLoadLast), false);

        /// <summary>
        /// 是否监控是否在选项卡中，如果是并监控到变化的自动切换到该选项卡，如果是<see cref="IsLoadLast"/>引发的就不会自动切换
        /// </summary>
        public bool IsAutoTabItem { get => GetValue(IsAutoTabItemProperty); set => SetValue(IsAutoTabItemProperty, value); }
        public static readonly StyledProperty<bool> IsAutoTabItemProperty = AvaloniaProperty.Register<ImageWatcher, bool>(nameof(IsAutoTabItem), false);

        /// <summary>
        /// 开始监听
        /// </summary>
        /// <returns>是否监听成功</returns>
        public bool Start()
        {
            try
            {
                FileWatcher.EnableRaisingEvents = false;

                var path = (Path ?? "").Trim();
                if (string.IsNullOrEmpty(path))
                    return false;

                var filter = Filter;
                if (System.IO.Path.HasExtension(path))
                {
                    var ext = System.IO.Path.GetFileName(path);
                    if (!string.IsNullOrEmpty(ext))
                        filter = ext;

                    path = System.IO.Path.GetDirectoryName(path);
                }

                Directory.CreateDirectory(path);

                if (IsLoadLast)
                {
                    DirectoryInfo directoryInfo = new DirectoryInfo(path);
                    var fileInfo = directoryInfo.EnumerateFileSystemInfos((string.IsNullOrEmpty(filter) ? "*" : filter), SearchOption.TopDirectoryOnly).OrderBy(o => o.LastWriteTime).FirstOrDefault();
                    //24小时内
                    if (fileInfo != null && (DateTime.Now - fileInfo.LastWriteTime).TotalHours <= 24)
                    {
                        FileSystemWatcher("IsLoadLast", new FileSystemEventArgs(WatcherChangeTypes.Changed, path, fileInfo.Name));
                    }
                }

                FileWatcher.Path = path;
                FileWatcher.Filter = filter;
                FileWatcher.NotifyFilter = NotifyFilters.Size | NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.LastAccess;
                FileWatcher.IncludeSubdirectories = false;
                FileWatcher.EnableRaisingEvents = true;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 停止监听
        /// </summary>
        public void Stop()
        {
            try
            {
                FileWatcher.EnableRaisingEvents = false;
            }
            catch (Exception)
            {

            }
        }

        string fullPath = string.Empty;
        bool isView = false;
        private void FileSystemWatcher(object sender, FileSystemEventArgs e)
        {
            if (fullPath == e.FullPath)
                return;
            else
                fullPath = e.FullPath;

            if (isView)
                return;

            try
            {

                isView = true;
                //防止大规模文件变化
                Task.Run(async () =>
                {
                    try
                    {
                        var path1 = string.Empty;
                        do
                        {
                            path1 = fullPath;
                            await Task.Delay(400);
                            var bitmap = await Task.Run(() => new Bitmap(path1));

                            Dispatcher.UIThread?.Invoke(() =>
                            {
                                if (IsAutoTabItem && sender.ToString() != "IsLoadLast")
                                {
                                    if (this.Parent is Avalonia.Controls.TabItem tabItem)
                                    {
                                        if (tabItem.Parent is Avalonia.Controls.TabControl tabControl)
                                        {
                                            tabControl.SelectedItem = tabItem;
                                        }
                                    }
                                }

                                Source = bitmap;
                            });
                        }
                        while (fullPath != path1);
                    }
                    catch (Exception)
                    {

                    }
                    finally
                    {
                        isView = false;
                    }
                });

            }
            catch (Exception)
            {
            }
        }
    }
}
