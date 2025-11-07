using System;
using System.IO;
using ESRI.ArcGIS.Geoprocessor;
using ESRI.ArcGIS.Geoprocessing;
using ESRI.ArcGIS.esriSystem;
using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.DataSourcesGDB;

namespace ArcEngineSDEFix
{
    /// <summary>
    /// 解决ArcEngine调用Python工具E_FAIL错误
    /// </summary>
    public class SDEToolRunner
    {
        /// <summary>
        /// 方法1：设置完整的GP环境后执行
        /// </summary>
        public static bool ExecuteWithFullEnvironment(string sdeFile, string featureClass, string whereClause, string toolboxPath)
        {
            Geoprocessor gp = null;
            
            try
            {
                // 1. 初始化Geoprocessor并设置环境
                gp = new Geoprocessor();
                gp.OverwriteOutput = true;
                
                // 2. 关键：设置工作空间环境变量
                string workspace = Path.GetDirectoryName(sdeFile);
                gp.SetEnvironmentValue("workspace", workspace);
                
                // 3. 设置临时工作空间（重要）
                string tempFolder = Path.GetTempPath();
                gp.SetEnvironmentValue("scratchWorkspace", tempFolder);
                
                // 4. 添加工具箱
                gp.AddToolbox(toolboxPath);
                
                // 5. 构建完整的要素类路径
                string fullFeaturePath = sdeFile + "\\" + featureClass;
                
                Console.WriteLine("Workspace: " + workspace);
                Console.WriteLine("SDE File: " + sdeFile);
                Console.WriteLine("Feature Class: " + featureClass);
                Console.WriteLine("Full Path: " + fullFeaturePath);
                Console.WriteLine("WHERE Clause: " + whereClause);
                
                // 6. 创建参数
                IVariantArray parameters = new VarArrayClass();
                parameters.Add(fullFeaturePath);
                parameters.Add(whereClause);
                
                // 7. 执行工具
                IGeoProcessorResult result = gp.Execute("DeleteFeaturesBySQL", parameters, null);
                
                if (result.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("执行成功");
                    return true;
                }
                else
                {
                    Console.WriteLine("执行失败: " + result.Status.ToString());
                    PrintGPMessages(gp);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("错误: " + ex.Message);
                if (gp != null)
                {
                    PrintGPMessages(gp);
                }
                return false;
            }
        }
        
        /// <summary>
        /// 方法2：验证SDE连接后执行
        /// </summary>
        public static bool ExecuteWithValidation(string sdeFile, string featureClass, string whereClause, string toolboxPath)
        {
            try
            {
                // 1. 首先验证SDE文件是否存在
                if (!File.Exists(sdeFile))
                {
                    Console.WriteLine("错误: SDE文件不存在 - " + sdeFile);
                    return false;
                }
                
                // 2. 尝试打开SDE工作空间验证连接
                if (!ValidateSDEConnection(sdeFile, featureClass))
                {
                    Console.WriteLine("错误: 无法验证SDE连接或要素类");
                    return false;
                }
                
                // 3. 初始化Geoprocessor
                Geoprocessor gp = new Geoprocessor();
                gp.OverwriteOutput = true;
                gp.AddToolbox(toolboxPath);
                
                // 4. 设置环境变量
                string workspace = Path.GetDirectoryName(sdeFile);
                gp.SetEnvironmentValue("workspace", workspace);
                
                // 5. 构建路径 - 注意路径分隔符
                string fullPath = string.Format(@"{0}\{1}", sdeFile, featureClass);
                
                // 6. 创建参数数组
                IVariantArray parameters = new VarArrayClass();
                parameters.Add(fullPath);
                parameters.Add(whereClause);
                
                // 7. 执行
                Console.WriteLine("开始执行删除工具...");
                IGeoProcessorResult result = gp.Execute("DeleteFeaturesBySQL", parameters, null);
                
                if (result.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("删除成功");
                    
                    // 获取结果
                    for (int i = 0; i < result.MessageCount; i++)
                    {
                        Console.WriteLine(result.GetMessage(i));
                    }
                    
                    return true;
                }
                else
                {
                    Console.WriteLine("删除失败");
                    PrintGPMessages(gp);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("异常: " + ex.Message);
                Console.WriteLine("Stack: " + ex.StackTrace);
                return false;
            }
        }
        
        /// <summary>
        /// 方法3：使用IGeoProcessor2接口（更稳定）
        /// </summary>
        public static bool ExecuteWithIGeoProcessor2(string sdeFile, string featureClass, string whereClause, string toolboxPath)
        {
            IGeoProcessor2 gp = null;
            
            try
            {
                // 使用IGeoProcessor2接口
                gp = new GeoProcessorClass();
                
                // 设置环境
                gp.OverwriteOutput = true;
                gp.LogHistory = false;
                
                // 添加工具箱
                gp.AddToolbox(toolboxPath);
                
                // 设置环境变量
                object workspace = Path.GetDirectoryName(sdeFile);
                gp.SetEnvironmentValue("workspace", ref workspace);
                
                // 构建参数
                IVariantArray parameters = new VarArrayClass();
                
                // 完整路径
                string fullPath = sdeFile + "\\" + featureClass;
                parameters.Add(fullPath);
                parameters.Add(whereClause);
                
                // 执行
                IGeoProcessorResult result = gp.Execute("DeleteFeaturesBySQL", parameters, null);
                
                if (result.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("成功执行");
                    return true;
                }
                else
                {
                    Console.WriteLine("执行失败");
                    object sev = null;
                    string messages = gp.GetMessages(ref sev);
                    Console.WriteLine(messages);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                if (gp != null)
                {
                    object sev = null;
                    string messages = gp.GetMessages(ref sev);
                    Console.WriteLine("GP Messages: " + messages);
                }
                return false;
            }
        }
        
        /// <summary>
        /// 方法4：直接使用Python执行（绕过GP）
        /// </summary>
        public static bool ExecuteDirectPython(string sdeFile, string featureClass, string whereClause, string pythonScript)
        {
            try
            {
                // 构建Python命令行
                string pythonExe = @"C:\Python27\ArcGIS10.x\python.exe"; // 根据实际路径修改
                string fullPath = sdeFile + "\\" + featureClass;
                
                // 创建临时Python脚本调用
                string tempScript = Path.GetTempFileName() + ".py";
                
                string scriptContent = string.Format(@"
import arcpy
import sys

try:
    input_fc = r'{0}'
    where_sql = ""{1}""
    
    temp_lyr = 'del_lyr'
    arcpy.MakeFeatureLayer_management(input_fc, temp_lyr, where_sql)
    
    result = arcpy.GetCount_management(temp_lyr)
    count = int(result[0])
    
    if count > 0:
        arcpy.DeleteFeatures_management(temp_lyr)
        print('Deleted ' + str(count) + ' features')
    else:
        print('No features to delete')
    
    arcpy.Delete_management(temp_lyr)
    sys.exit(0)
    
except Exception as e:
    print('Error: ' + str(e))
    sys.exit(1)
", fullPath, whereClause);
                
                File.WriteAllText(tempScript, scriptContent);
                
                // 执行Python脚本
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = pythonExe;
                psi.Arguments = tempScript;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                
                System.Diagnostics.Process proc = System.Diagnostics.Process.Start(psi);
                string output = proc.StandardOutput.ReadToEnd();
                string error = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                
                Console.WriteLine("Output: " + output);
                if (!string.IsNullOrEmpty(error))
                {
                    Console.WriteLine("Error: " + error);
                }
                
                // 清理临时文件
                File.Delete(tempScript);
                
                return proc.ExitCode == 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("执行Python失败: " + ex.Message);
                return false;
            }
        }
        
        /// <summary>
        /// 验证SDE连接
        /// </summary>
        private static bool ValidateSDEConnection(string sdeFile, string featureClassName)
        {
            try
            {
                Console.WriteLine("验证SDE连接: " + sdeFile);
                
                // 打开SDE工作空间
                IWorkspaceFactory wsFactory = new SdeWorkspaceFactoryClass();
                IWorkspace workspace = wsFactory.OpenFromFile(sdeFile, 0);
                
                if (workspace == null)
                {
                    Console.WriteLine("无法打开工作空间");
                    return false;
                }
                
                // 转换为要素工作空间
                IFeatureWorkspace featureWorkspace = workspace as IFeatureWorkspace;
                
                if (featureWorkspace == null)
                {
                    Console.WriteLine("不是有效的要素工作空间");
                    return false;
                }
                
                // 尝试打开要素类
                IFeatureClass featureClass = featureWorkspace.OpenFeatureClass(featureClassName);
                
                if (featureClass == null)
                {
                    Console.WriteLine("无法打开要素类: " + featureClassName);
                    return false;
                }
                
                Console.WriteLine("SDE连接验证成功");
                Console.WriteLine("要素类名称: " + featureClass.AliasName);
                Console.WriteLine("要素数量: " + featureClass.FeatureCount(null));
                
                // 释放COM对象
                System.Runtime.InteropServices.Marshal.ReleaseComObject(featureClass);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(workspace);
                
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("验证SDE连接失败: " + ex.Message);
                return false;
            }
        }
        
        /// <summary>
        /// 打印GP消息
        /// </summary>
        private static void PrintGPMessages(Geoprocessor gp)
        {
            if (gp.MessageCount > 0)
            {
                Console.WriteLine("GP消息:");
                for (int i = 0; i < gp.MessageCount; i++)
                {
                    Console.WriteLine("  " + gp.GetMessage(i));
                }
            }
        }
    }
    
    /// <summary>
    /// 解决方案主类
    /// </summary>
    public class Solution
    {
        /// <summary>
        /// 推荐的解决方案
        /// </summary>
        public static bool ExecuteDeleteTool(string sdeFile, string featureClass, string whereClause, string toolboxPath)
        {
            try
            {
                Console.WriteLine("=== 开始执行删除工具 ===");
                
                // 步骤1: 验证输入
                if (!File.Exists(sdeFile))
                {
                    Console.WriteLine("SDE文件不存在: " + sdeFile);
                    return false;
                }
                
                if (!File.Exists(toolboxPath))
                {
                    Console.WriteLine("工具箱文件不存在: " + toolboxPath);
                    return false;
                }
                
                // 步骤2: 创建GP并设置环境
                Geoprocessor gp = new Geoprocessor();
                
                // 关键设置
                gp.OverwriteOutput = true;
                gp.AddOutputsToMap = false;
                
                // 设置工作空间 - 重要！
                string workspace = Path.GetDirectoryName(sdeFile);
                gp.SetEnvironmentValue("workspace", workspace);
                gp.SetEnvironmentValue("scratchWorkspace", Path.GetTempPath());
                
                // 添加工具箱
                gp.AddToolbox(toolboxPath);
                
                // 步骤3: 构建参数
                // 注意：路径格式很重要
                string fullPath = Path.Combine(sdeFile, featureClass);
                fullPath = fullPath.Replace("\\\\", "\\");  // 避免双斜杠
                
                Console.WriteLine("完整路径: " + fullPath);
                Console.WriteLine("WHERE条件: " + whereClause);
                
                IVariantArray parameters = new VarArrayClass();
                parameters.Add(fullPath);
                parameters.Add(whereClause);
                
                // 步骤4: 执行工具
                IGeoProcessorResult result = gp.Execute("DeleteFeaturesBySQL", parameters, null);
                
                // 步骤5: 处理结果
                if (result.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("=== 执行成功 ===");
                    
                    // 显示所有消息
                    for (int i = 0; i < result.MessageCount; i++)
                    {
                        Console.WriteLine(result.GetMessage(i));
                    }
                    
                    return true;
                }
                else
                {
                    Console.WriteLine("=== 执行失败 ===");
                    Console.WriteLine("状态: " + result.Status.ToString());
                    
                    // 显示错误消息
                    for (int i = 0; i < result.MessageCount; i++)
                    {
                        Console.WriteLine(result.GetMessage(i));
                    }
                    
                    // 显示GP消息
                    for (int i = 0; i < gp.MessageCount; i++)
                    {
                        Console.WriteLine(gp.GetMessage(i));
                    }
                    
                    return false;
                }
            }
            catch (System.Runtime.InteropServices.COMException comEx)
            {
                Console.WriteLine("COM异常: " + comEx.Message);
                Console.WriteLine("错误代码: 0x" + comEx.ErrorCode.ToString("X"));
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine("异常: " + ex.Message);
                Console.WriteLine("堆栈: " + ex.StackTrace);
                return false;
            }
        }
    }
}