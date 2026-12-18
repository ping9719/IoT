using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Ping9719.AvaloniaEx;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Ping9719.IoT.Demo
{
    /// <summary>
    /// 工具树节点（带选中态）
    /// </summary>
    public partial class ToolNode : ObservableObject
    {
        [ObservableProperty]
        public partial ToolDescriptor Tool { get; set; }

        [ObservableProperty]
        public partial string Title { get; set; } = string.Empty;

        /// <summary>是否为左侧当前选中项（单击选中，双击打开）</summary>
        [ObservableProperty]
        public partial bool IsSelected { get; set; }

        /// <summary>
        /// 当前用户是否有权限使用该工具（登出/切换用户时刷新）
        /// </summary>
        [ObservableProperty]
        public partial bool IsEnabled { get; set; } = true;
    }

    /// <summary>
    /// 工具树二级分组
    /// </summary>
    public class ToolSubGroup
    {
        public string Name { get; set; } = string.Empty;
        public bool HasName => !string.IsNullOrEmpty(Name);
        public List<ToolNode> Tools { get; set; } = new List<ToolNode>();
    }

    /// <summary>
    /// 工具树一级分组
    /// </summary>
    public partial class ToolGroup : ObservableObject
    {
        /// <summary>分组键（不随语言变化）</summary>
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        /// <summary>展开状态变化回调（用于写入配置）</summary>
        public Action<ToolGroup> ExpandChanged { get; set; }

        [ObservableProperty]
        public partial bool IsExpanded { get; set; } = true;

        partial void OnIsExpandedChanged(bool value) => ExpandChanged?.Invoke(this);

        public List<ToolSubGroup> Subs { get; set; } = new List<ToolSubGroup>();
    }

    /// <summary>
    /// 左侧工具树（带搜索、选中态）
    /// </summary>
    public partial class ToolTreeViewModel : ViewModelBase
    {
        [ObservableProperty]
        public partial string SearchText { get; set; } = string.Empty;

        /// <summary>
        /// 主页入口（置顶固定项）
        /// </summary>
        public ToolNode Home { get; } = new ToolNode { Tool = ToolCatalog.Find(ToolCatalog.HomeKey) };

        /// <summary>
        /// 分组列表（不含主页）
        /// </summary>
        public ObservableCollection<ToolGroup> Groups { get; } = new ObservableCollection<ToolGroup>();

        /// <summary>
        /// 是否没有搜索匹配
        /// </summary>
        [ObservableProperty]
        public partial bool HasNoResult { get; set; }

        public ToolTreeViewModel()
        {
            Rebuild();
            //登录状态变化时刷新可用状态
            LocalStatic.UserInfo.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(UserInfo.Auths) || e.PropertyName == nameof(UserInfo.User))
                    Dispatcher.UIThread.Post(UpdateState);
            };
            Loc.LanguageChanged += () => Dispatcher.UIThread.Post(Rebuild);
        }

        partial void OnSearchTextChanged(string value) => Rebuild();

        /// <summary>
        /// 清空搜索
        /// </summary>
        public void ClearSearch() => SearchText = string.Empty;

        private void Rebuild()
        {
            var collapsed = LocalStatic.Config.Sys.RememberGroupExpand
                ? (LocalStatic.Config.Ui.CollapsedToolGroups ?? new List<string>()).ToHashSet()
                : new HashSet<string>();
            Groups.Clear();
            var search = SearchText?.Trim() ?? string.Empty;
            var hasSearch = search.Length > 0;

            foreach (var groupKey in ToolCatalog.GroupOrder)
            {
                if (groupKey == "主页")
                    continue;
                var tools = ToolCatalog.Tools.Where(o => o.GroupSource == groupKey).ToList();
                if (hasSearch)
                    tools = tools.Where(o => Match(o, search)).ToList();
                if (!tools.Any())
                    continue;

                var groupName = Loc.T(groupKey);
                var group = new ToolGroup { Key = groupKey, Name = groupName, IsExpanded = !collapsed.Contains(groupKey) };
                group.ExpandChanged = OnGroupExpandedChanged;
                foreach (var subKey in ToolCatalog.SubGroupOrder)
                {
                    var subTools = tools.Where(o => o.SubGroupSource == subKey).Select(o => new ToolNode { Tool = o }).ToList();
                    if (subTools.Any())
                        group.Subs.Add(new ToolSubGroup { Name = Loc.T(subKey), Tools = subTools });
                }
                var noSub = tools.Where(o => string.IsNullOrEmpty(o.SubGroup)).Select(o => new ToolNode { Tool = o }).ToList();
                if (noSub.Any())
                    group.Subs.Add(new ToolSubGroup { Name = string.Empty, Tools = noSub });

                Groups.Add(group);
            }

            HasNoResult = hasSearch && Groups.Count == 0;
            Home.Title = Loc.T(Home.Tool.TitleSource);
            UpdateState();
        }

        private void OnGroupExpandedChanged(ToolGroup group)
        {
            if (!LocalStatic.Config.Sys.RememberGroupExpand)
                return;
            try
            {
                var visibleKeys = Groups.Select(o => o.Key).ToHashSet();
                var collapsed = (LocalStatic.Config.Ui.CollapsedToolGroups ?? new List<string>())
                    .Where(o => !visibleKeys.Contains(o))
                    .ToList();
                collapsed.AddRange(Groups.Where(o => !o.IsExpanded).Select(o => o.Key));
                LocalStatic.Config.Ui.CollapsedToolGroups = collapsed.Distinct().ToList();
                LocalStatic.Config.Save();
            }
            catch { }
        }

        private static bool Match(ToolDescriptor tool, string search)
        {
            return tool.TitleSource.Contains(search, StringComparison.OrdinalIgnoreCase)
                   || tool.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
                   || tool.Key.Contains(search, StringComparison.OrdinalIgnoreCase)
                   || tool.SubGroupSource.Contains(search, StringComparison.OrdinalIgnoreCase)
                   || tool.SubGroup.Contains(search, StringComparison.OrdinalIgnoreCase)
                   || (tool.Keywords?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false);
        }

        /// <summary>
        /// 当前选中的工具（左侧高亮）
        /// </summary>
        private string SelectedToolKey { get; set; } = ToolCatalog.HomeKey;

        /// <summary>
        /// 选中工具（单击）
        /// </summary>
        public void Select(ToolNode node)
        {
            if (node == null)
                return;
            SelectedToolKey = node.Tool.Key;
            UpdateState();
        }

        /// <summary>
        /// 同步选中态与权限可用状态
        /// </summary>
        private void UpdateState()
        {
            Home.IsSelected = Home.Tool.Key == SelectedToolKey;
            Home.IsEnabled = Home.Tool.Auth == null || AuthConverter.IsAuth(Home.Tool.Auth);
            foreach (var g in Groups)
                foreach (var s in g.Subs)
                    foreach (var n in s.Tools)
                    {
                        n.IsSelected = n.Tool.Key == SelectedToolKey;
                        n.IsEnabled = n.Tool.Auth == null || AuthConverter.IsAuth(n.Tool.Auth);
                    }
        }

        /// <summary>
        /// 打开工具
        /// </summary>
        public void OpenTool(ToolDescriptor tool)
        {
            if (tool == null)
                return;
            if (tool.Auth.HasValue && !AuthConverter.IsAuth((int)tool.Auth.Value))
            {
                WindowNotification.Warning(Loc.F(Loc.T("没有[{0}]的权限，请联系管理员。"), tool.Title));
                return;
            }
            Workspace.Instance.Open(tool, LocalStatic.Config.Sys.AllowMultiOpen);
        }
    }
}
