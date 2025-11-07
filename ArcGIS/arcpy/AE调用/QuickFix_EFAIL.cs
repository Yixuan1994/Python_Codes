using System;
using System.IO;
using ESRI.ArcGIS.Geoprocessor;
using ESRI.ArcGIS.Geoprocessing;
using ESRI.ArcGIS.esriSystem;

namespace QuickFix
{
    /// <summary>
    /// E_FAIL错误快速解决方案
    /// </summary>
    public class QuickSolution
    {
        /// <summary>
        /// 最可能成功的方法
        /// </summary>
        public static bool DeleteFeatures(string sdeFile, string featureClass, string whereClause, string toolboxPath)
        {
            try
            {
                // 1. 创建Geoprocessor
                Geoprocessor gp = new Geoprocessor();
                
                // 2. 关键设置 - 解决E_FAIL的核心
                gp.OverwriteOutput = true;
                gp.AddOutputsToMap = false;  // 重要：ArcEngine中设为false
                
                // 3. 设置临时工作空间（关键）
                string tempPath = Environment.GetEnvironmentVariable("TEMP") ?? @"C:\Temp";
                gp.SetEnvironmentValue("scratchWorkspace", tempPath);
                
                // 4. 添加工具箱
                gp.AddToolbox(toolboxPath);
                
                // 5. 构建正确的路径格式
                // 关键：使用正斜杠或双反斜杠
                string fullPath = sdeFile + "/" + featureClass;
                // 或者: string fullPath = sdeFile + "\\" + featureClass;
                
                Console.WriteLine("执行路径: " + fullPath);
                
                // 6. 设置参数
                IVariantArray parameters = new VarArrayClass();
                parameters.Add(fullPath);
                parameters.Add(whereClause);
                
                // 7. 执行
                IGeoProcessorResult result = gp.Execute("DeleteFeaturesBySQL", parameters, null);
                
                // 8. 检查结果
                bool success = (result.Status == esriJobStatus.esriJobSucceeded);
                
                // 打印消息
                for (int i = 0; i < gp.MessageCount; i++)
                {
                    Console.WriteLine(gp.GetMessage(i));
                }
                
                return success;
            }
            catch (Exception ex)
            {
                Console.WriteLine("错误: " + ex.Message);
                return false;
            }
        }
        
        /// <summary>
        /// 备选方案：创建要素图层后删除
        /// </summary>
        public static bool DeleteFeaturesAlternative(string sdeFile, string featureClass, string whereClause)
        {
            try
            {
                Geoprocessor gp = new Geoprocessor();
                gp.OverwriteOutput = true;
                
                string fullPath = sdeFile + "\\" + featureClass;
                
                // 先创建要素图层
                MakeFeatureLayer makeLayer = new MakeFeatureLayer();
                makeLayer.in_features = fullPath;
                makeLayer.out_layer = "temp_layer";
                makeLayer.where_clause = whereClause;
                
                gp.Execute(makeLayer, null);
                
                // 获取要素数量
                GetCount getCount = new GetCount();
                getCount.in_rows = "temp_layer";
                IGeoProcessorResult countResult = gp.Execute(getCount, null) as IGeoProcessorResult;
                
                string count = countResult.GetOutput(0).GetAsText();
                Console.WriteLine("找到 " + count + " 个要素");
                
                // 删除要素
                DeleteFeatures deleteFeatures = new DeleteFeatures();
                deleteFeatures.in_features = "temp_layer";
                
                IGeoProcessorResult deleteResult = gp.Execute(deleteFeatures, null) as IGeoProcessorResult;
                
                if (deleteResult.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("成功删除 " + count + " 个要素");
                    return true;
                }
                
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine("备选方案失败: " + ex.Message);
                return false;
            }
        }
    }
    
    /// <summary>
    /// 诊断工具
    /// </summary>
    public class Diagnostics
    {
        /// <summary>
        /// 诊断环境问题
        /// </summary>
        public static void DiagnoseEnvironment(string sdeFile, string featureClass, string toolboxPath)
        {
            Console.WriteLine("=== 环境诊断 ===");
            
            // 1. 检查文件存在性
            Console.WriteLine("SDE文件存在: " + File.Exists(sdeFile));
            Console.WriteLine("工具箱存在: " + File.Exists(toolboxPath));
            
            // 2. 检查路径格式
            Console.WriteLine("SDE路径: " + sdeFile);
            Console.WriteLine("要素类: " + featureClass);
            
            // 3. 测试不同的路径格式
            string[] pathFormats = new string[]
            {
                sdeFile + "\\" + featureClass,
                sdeFile + "/" + featureClass,
                Path.Combine(sdeFile, featureClass),
                string.Format(@"{0}\{1}", sdeFile, featureClass)
            };
            
            Console.WriteLine("\n可能的路径格式:");
            foreach (string path in pathFormats)
            {
                Console.WriteLine("  " + path);
            }
            
            // 4. 检查ArcGIS许可
            try
            {
                IAoInitialize aoInit = new AoInitializeClass();
                esriLicenseStatus status = aoInit.CheckOutExtension(esriLicenseExtensionCode.esriLicenseExtensionCodeSpatialAnalyst);
                Console.WriteLine("\nArcGIS许可状态: " + status.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine("\n许可检查失败: " + ex.Message);
            }
            
            // 5. 测试Geoprocessor
            try
            {
                Geoprocessor gp = new Geoprocessor();
                Console.WriteLine("Geoprocessor创建: 成功");
                
                // 测试添加工具箱
                gp.AddToolbox(toolboxPath);
                Console.WriteLine("工具箱添加: 成功");
                
                // 列出工具
                IGpEnumList tools = gp.ListTools("*Delete*");
                string tool = tools.Next();
                Console.WriteLine("\n包含Delete的工具:");
                while (tool != null)
                {
                    Console.WriteLine("  " + tool);
                    tool = tools.Next();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Geoprocessor测试失败: " + ex.Message);
            }
        }
    }
    
    /// <summary>
    /// 主程序示例
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            // 初始化ArcGIS许可
            IAoInitialize aoInit = new AoInitializeClass();
            esriLicenseStatus licStatus = aoInit.Initialize(esriLicenseProductCode.esriLicenseProductCodeEngine);
            
            if (licStatus != esriLicenseStatus.esriLicenseCheckedOut)
            {
                Console.WriteLine("许可初始化失败");
                return;
            }
            
            try
            {
                // 您的参数
                string sdeFile = @"D:\Coding\ArcEngine\ConsoleApp2\bin\Debug\tmp\sdeTmp\Tmp.sde";
                string featureClass = "ZD_JSYDSYQ_DB";
                string whereClause = "QXDM='320981'";
                string toolboxPath = @"C:\Path\To\MyOwnTools.tbx";  // 修改为实际路径
                
                // 先运行诊断
                Console.WriteLine("运行诊断...\n");
                Diagnostics.DiagnoseEnvironment(sdeFile, featureClass, toolboxPath);
                
                Console.WriteLine("\n按任意键继续执行删除...");
                Console.ReadKey();
                
                // 执行删除
                Console.WriteLine("\n执行删除操作...");
                bool success = QuickSolution.DeleteFeatures(sdeFile, featureClass, whereClause, toolboxPath);
                
                if (!success)
                {
                    Console.WriteLine("\n尝试备选方案...");
                    success = QuickSolution.DeleteFeaturesAlternative(sdeFile, featureClass, whereClause);
                }
                
                Console.WriteLine("\n最终结果: " + (success ? "成功" : "失败"));
            }
            finally
            {
                aoInit.Shutdown();
            }
            
            Console.WriteLine("\n按任意键退出...");
            Console.ReadKey();
        }
    }
}