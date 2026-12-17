using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 一个打开的工具文档（标签页）
    /// </summary>
    public partial class DocumentItem : ObservableObject
    {
        public string Key { get; set; } = string.Empty;
        public string ToolKey { get; set; } = string.Empty;
        /// <summary>用户是否右键重命名过</summary>
        public bool IsRenamed { get; set; }

        [ObservableProperty]
        public partial string Title { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        /// <summary>
        /// 是否可关闭（所有标签一致）
        /// </summary>
        public bool CanClose { get; set; } = true;
        /// <summary>
        /// 页面内容（懒创建，切换不销毁）
        /// </summary>
        public Control Content { get; set; }
        /// <summary>
        /// 浮动窗口（null表示在主工作区）
        /// </summary>
        public FloatingDocumentWindow FloatWindow { get; set; }

        [ObservableProperty]
        public partial bool IsActive { get; set; }

        public bool IsFloating => FloatWindow != null;
    }

    /// <summary>
    /// 多标签工作区：多开、关闭、拖动排序、拖出独立窗口、停靠回来。
    /// 布局记忆在 JsConfig。
    /// </summary>
    public partial class Workspace : ObservableObject
    {
        public static Workspace Instance { get; } = new Workspace();

        /// <summary>
        /// 主工作区的文档（按标签顺序）
        /// </summary>
        public ObservableCollection<DocumentItem> Documents { get; } = new ObservableCollection<DocumentItem>();

        [ObservableProperty]
        public partial DocumentItem Active { get; set; }

        partial void OnActiveChanged(DocumentItem oldValue, DocumentItem newValue)
        {
            if (oldValue != null)
                oldValue.IsActive = false;
            if (newValue != null)
                newValue.IsActive = true;
        }

        /// <summary>
        /// 打开或激活工具
        /// </summary>
        public Workspace()
        {
            Loc.LanguageChanged += () =>
            {
                foreach (var doc in Documents.Concat(floatingDocs))
                {
                    if (!doc.IsRenamed && !string.IsNullOrEmpty(doc.ToolKey))
                        doc.Title = ToolCatalog.TitleOf(doc.ToolKey);
                }
            };
        }

        /// <summary>
        /// 打开工具。allowMultiple=true 时同一工具可打开多个独立标签。
        /// </summary>
        public DocumentItem Open(ToolDescriptor tool, bool allowMultiple = false)
        {
            if (tool == null)
                return null;

            DocumentItem doc = null;
            if (!allowMultiple)
                doc = Documents.FirstOrDefault(o => o.Key == tool.Key)
                      ?? floatingDocs.FirstOrDefault(o => o.Key == tool.Key);
            if (doc == null)
            {
                doc = new DocumentItem
                {
                    Key = tool.Key,
                    ToolKey = tool.Key,
                    Title = tool.Title,
                    Icon = tool.Icon,
                };
                Documents.Add(doc);
            }

            if (doc.Content == null)
                doc.Content = tool.Create();

            if (doc.IsFloating)
                doc.FloatWindow.Activate();
            else
                Active = doc;

            SaveLayout();
            return doc;
        }

        /// <summary>
        /// 激活
        /// </summary>
        public void Activate(DocumentItem doc)
        {
            if (doc == null)
                return;
            if (doc.IsFloating)
                doc.FloatWindow.Activate();
            else if (Documents.Contains(doc))
                Active = doc;
        }

        /// <summary>
        /// 关闭文档
        /// </summary>
        public void Close(DocumentItem doc)
        {
            if (doc == null || !doc.CanClose)
                return;

            if (doc.IsFloating)
            {
                var w = doc.FloatWindow;
                doc.FloatWindow = null;
                w?.Close();
            }

            var index = Documents.IndexOf(doc);
            if (index >= 0)
                Documents.Remove(doc);
            floatingDocs.Remove(doc);

            //释放页面资源
            (doc.Content as IDisposable)?.Dispose();
            doc.Content = null;

            if (Active == doc)
            {
                var next = Documents.ElementAtOrDefault(Math.Max(0, index - 1)) ?? Documents.FirstOrDefault();
                Active = next;
            }
            SaveLayout();
        }

        /// <summary>
        /// 关闭除指定文档外的全部
        /// </summary>
        public void CloseOthers(DocumentItem keep)
        {
            foreach (var doc in Documents.Where(o => o != keep).ToList())
                Close(doc);
            foreach (var doc in floatingDocs.Where(o => o != keep).ToList())
                Close(doc);
        }

        /// <summary>
        /// 关闭全部标签
        /// </summary>
        public void CloseAll()
        {
            foreach (var doc in Documents.ToList())
                Close(doc);
            foreach (var doc in floatingDocs.ToList())
                Close(doc);
        }

        /// <summary>
        /// 移动标签位置
        /// </summary>
        public void Move(DocumentItem doc, int newIndex, bool save = true)
        {
            var old = Documents.IndexOf(doc);
            if (old < 0)
                return;
            newIndex = Math.Clamp(newIndex, 0, Documents.Count - 1);
            if (old == newIndex)
                return;
            Documents.Move(old, newIndex);
            if (save)
                SaveLayout();
        }

        private readonly System.Collections.Generic.List<DocumentItem> floatingDocs = new();

        /// <summary>
        /// 拖出为独立窗口
        /// </summary>
        public void Float(DocumentItem doc)
        {
            if (doc == null || doc.IsFloating)
                return;

            var index = Documents.IndexOf(doc);
            if (Active == doc)
                Active = Documents.ElementAtOrDefault(index + 1) ?? Documents.ElementAtOrDefault(index - 1);
            if (index >= 0)
                Documents.Remove(doc);

            var win = new FloatingDocumentWindow(doc);
            doc.FloatWindow = win;
            floatingDocs.Add(doc);
            win.Show();
            SaveLayout();
        }

        /// <summary>
        /// 浮动窗口停靠回主工作区
        /// </summary>
        public void Dock(DocumentItem doc)
        {
            if (doc == null || !doc.IsFloating)
                return;

            var win = doc.FloatWindow;
            doc.FloatWindow = null;
            floatingDocs.Remove(doc);
            win?.DetachAndClose();

            if (!Documents.Contains(doc))
                Documents.Add(doc);
            Active = doc;
            SaveLayout();
        }

        /// <summary>
        /// 浮动窗口被用户关闭：停靠回主工作区（保留页面与连接）
        /// </summary>
        internal void OnFloatWindowClosed(DocumentItem doc)
        {
            if (doc.FloatWindow == null)
                return;//已在Dock中处理
            doc.FloatWindow = null;
            floatingDocs.Remove(doc);
            if (!Documents.Contains(doc))
                Documents.Add(doc);
            Active = doc;
            SaveLayout();
        }

        /// <summary>
        /// 保存布局到 JsConfig
        /// </summary>
        public void SaveLayout()
        {
            try
            {
                var ui = LocalStatic.Config.Ui;
                ui.OpenTools = Documents.Select(o => o.Key).ToList();
                ui.ActiveTool = Active?.Key ?? string.Empty;
                LocalStatic.Config.Save();
            }
            catch { }
        }

        /// <summary>
        /// 恢复上次的布局
        /// </summary>
        public void RestoreLayout()
        {
            try
            {
                var ui = LocalStatic.Config.Ui;
                var savedTools = ui.OpenTools?.ToList() ?? new System.Collections.Generic.List<string>();
                var savedActive = ui.ActiveTool;
                //首次启动（没有保存过布局）默认打开主页
                if (savedTools.Count == 0)
                {
                    var home = ToolCatalog.Find(ToolCatalog.HomeKey);
                    if (home != null)
                        Open(home);
                    return;
                }
                foreach (var key in savedTools)
                {
                    var tool = ToolCatalog.Find(key);
                    if (tool != null)
                        Open(tool, true);
                }
                Active = Documents.FirstOrDefault(o => o.Key == savedActive) ?? Documents.FirstOrDefault();
            }
            catch
            {
                if (Documents.Count == 0)
                {
                    var home = ToolCatalog.Find(ToolCatalog.HomeKey);
                    if (home != null)
                        Open(home);
                }
                Active = Documents.FirstOrDefault();
            }
        }

        /// <summary>
        /// 重命名标签（右键菜单）
        /// </summary>
        public void Rename(DocumentItem doc, string title)
        {
            if (doc == null || string.IsNullOrWhiteSpace(title))
                return;
            doc.Title = title.Trim();
            doc.IsRenamed = true;
        }

        /// <summary>
        /// 重置布局（关闭全部，恢复默认主页）
        /// </summary>
        public void ResetLayout()
        {
            CloseAll();
            var home = ToolCatalog.Find(ToolCatalog.HomeKey);
            if (home != null)
                Open(home);
            else
                Active = Documents.FirstOrDefault();
            SaveLayout();
        }
    }
}