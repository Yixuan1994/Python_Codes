using ESRI.ArcGIS.esriSystem;
using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.Geoprocessing;
using System;
using System.IO;

namespace ConsoleApp2
{

    public class GPBatchDeleteWithConnection
    {
        public string ExecuteBatchDelete(IFeatureClass pInputFeaCls, string whereClause)
        {
            try
            {
                // 创建Geoprocessor对象
                IGeoProcessor2 gp = new GeoProcessorClass();
                gp.OverwriteOutput = true;

                // GP工具路径
                //string toolPath = @"\DeleteFeaturesByBatch.pyt\DeleteFeaturesByBatch";

                

                // 设置环境
                gp.OverwriteOutput = true;
                gp.LogHistory = true;
                gp.AddOutputsToMap = false;

                // 4. 设置工作空间（重要！）
                string sWksFullPath = ZtGeo.AeUtils.WorkspaceUtils.GetCatalogPath((pInputFeaCls as IDataset).Workspace);
                gp.SetEnvironmentValue("workspace", sWksFullPath);
                gp.SetEnvironmentValue("scratchWorkspace", Path.GetTempPath());

                gp.AddToolbox(@"H:\WorkFiles\ZTGEO\GPTools\MyOwnTools.tbx");

                // 准备参数数组
                IVariantArray parameters = new VarArrayClass();
                string sFeaClsFullPath = System.IO.Path.Combine(sWksFullPath, ZtGeo.AeUtils.FeatureClassUtils.GetPureName((pInputFeaCls as IDataset).Name));
                parameters.Add($"{sFeaClsFullPath}");
                parameters.Add($"{whereClause}");

                // 执行GP工具
                Console.WriteLine($"参数0：{sFeaClsFullPath}");
                Console.WriteLine($"参数1：{whereClause}");
                ZtGeo.CommonUtils.LogWriter.WriteLog(ConstDef.LOG, $"参数0：{sFeaClsFullPath}");
                ZtGeo.CommonUtils.LogWriter.WriteLog(ConstDef.LOG, $"参数1：{whereClause}");
                IGeoProcessorResult result = gp.Execute("DeleteFeaturesByCursor", parameters, null);
                //string sPyFile = @"H:\WorkFiles\ZTGEO\GPTools\delete_features_cursor.py";
                //IGeoProcessorResult result = gp.Execute(sPyFile, parameters, null);

                // 等待执行完成
                while (result.Status == esriJobStatus.esriJobExecuting)
                {
                    System.Threading.Thread.Sleep(1000);
                }

                // 检查执行结果
                if (result.Status == esriJobStatus.esriJobSucceeded)
                {
                    // 获取输出消息
                    string outputMessage = result.GetOutput(9).ToString();
                    return outputMessage;
                }
                else
                {
                    string errorMessage = "GP工具执行失败: ";
                    for (int i = 0; i < gp.MessageCount; i++)
                    {
                        errorMessage += gp.GetMessage(i) + " ";
                    }
                    throw new Exception(errorMessage);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("调用GP工具失败: " + ex.Message, ex);
            }
        }

        public bool Execute(string sFeaClsFullPath, string whereClause)
        {
            try
            {
                // 1. 创建Geoprocessor
                IGeoProcessor2 gp = new GeoProcessorClass();

                // 2. 关键设置 - 解决E_FAIL的核心
                gp.OverwriteOutput = true;
                gp.AddOutputsToMap = false;  // 重要：ArcEngine中设为false

                // 3. 设置临时工作空间（关键）
                string tempPath = Environment.GetEnvironmentVariable("TEMP") ?? @"C:\Temp";
                gp.SetEnvironmentValue("scratchWorkspace", tempPath);

                // 4. 添加工具箱
                gp.AddToolbox(@"H:\WorkFiles\ZTGEO\GPTools\MyOwnTools.tbx");

                // 6. 设置参数
                IVariantArray parameters = new VarArrayClass();
                parameters.Add(sFeaClsFullPath);
                parameters.Add(whereClause);

                // 7. 执行
                IGeoProcessorResult result = gp.Execute("DeleteFeaturesBySQL", parameters, null);

                // 8. 检查结果
                bool success = (result.Status == esriJobStatus.esriJobSucceeded);

                // 打印消息
                if (!success)
                {
                    for (int i = 0; i < gp.MessageCount; i++)
                    {
                        Console.WriteLine(gp.GetMessage(i));
                    }
                }

                return success;
            }
            catch (Exception e)
            {
                Console.WriteLine($"执行失败：{e.Message}");
                return false;
            }
        }
    }
}
