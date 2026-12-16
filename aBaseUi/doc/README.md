>项目模板版本（v 26.06）  @ 2026

## 项目介绍
	此项目是用于快速开发跨平台桌面端程序。


## 开始使用
### 重要提示：
项目运行需要将`Ping9719.IoT.Demo\data`中的`data`整个目录复制到`\Ping9719.IoT.Demo\bin\Debug\net x.x\`中


## 权限
	IsEnabled="{Binding Auths,ConverterParameter={x:Static local:AuthEnum.调试},Source={x:Static local:LocalStatic.UserInfo},Converter={StaticResource AuthConverter}}"
	IsVisible="{Binding Auths,ConverterParameter={x:Static local:AuthEnum.调试},Source={x:Static local:LocalStatic.UserInfo},Converter={StaticResource AuthConverter}}"

## 其他包推荐
[TouchSocket] Socket库   
[Flurl] url解析库   
[ScottPlot] 千万级图表库   

## 常见问题
#### 问：如何更改项目图标？ 
>去‘\Resources’中替换掉‘Logo.ico’和‘Logo.png’后重新生成项目即可。注意你的项目如果没有任何更改那么重新生成将不会起作用，你可以将‘Ping9719.IoT.Demo.exe’删除后再重新生成即可。
#### 问：字体图标不够用，我如何使用其他字体图标？
>浏览器打开"Resources\Fonts\demo\demo_index.html"后点击左上角的Logo即可进入到阿里矢量图标库。搜索比如‘主页’选择单色图标（加入购物车-选择购物车-添加至项目-下载到本地-解压-重命名-拷贝到‘\Fonts’），在项目中选中它右键属性，生成操作设置为资源即可。
#### 问：如何使用通知？    
>使用“WindowNotification”。   
#### 问：绑定高级用法：
>1.Bool取反：`IsVisible="{Binding !AllowInput}"`</br>
>2.找父级的：`Fill="{Binding $parent[Button].Foreground}"`</br>
>3.找本级的：`Width="{Binding $self.Bounds.Height}"`</br>
>4.找名称的：`Fill="{Binding #名称.Foreground}"`</br>
#### 问：如何使用UI线程：
>1.推荐：`Dispatcher.UIThread?.Post(() => { });`</br>
>2.等待：`Dispatcher.UIThread?.Invoke(() => { });`</br>
#### 问：如何获取数据库的时间？
>Ado.QuerySingle(()=> Datetime.now);