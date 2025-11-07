import arcpy
import os

class Toolbox(object):
    def __init__(self):
        """Define the toolbox (the name of the toolbox is the name of the .pyt file)."""
        self.label = "Batch Delete Toolbox"
        self.alias = "BatchDelete"
        self.tools = [DeleteFeaturesByBatch]

class DeleteFeaturesByBatch(object):
    def __init__(self):
        """Define the tool (tool name is the name of the class)."""
        self.label = "Batch Delete Features"
        self.description = "Batch delete features by condition with batch size control"
        self.canRunInBackground = False

    def getParameterInfo(self):
        """Define parameter definitions"""
        
        # 参数1: 数据库平台
        param0 = arcpy.Parameter(
            displayName="Database Platform",
            name="database_platform",
            datatype="GPString",
            parameterType="Required",
            direction="Input")
        param0.filter.type = "ValueList"
        param0.filter.list = ["Oracle", "SQL Server", "PostgreSQL"]
        param0.value = "Oracle"
        
        # 参数2: 服务器IP地址
        param1 = arcpy.Parameter(
            displayName="Server IP",
            name="server_ip",
            datatype="GPString",
            parameterType="Required",
            direction="Input")
        param1.value = "172.18.2.50"
        
        # 参数3: 实例名/服务名
        param2 = arcpy.Parameter(
            displayName="Instance/Service Name",
            name="instance_name",
            datatype="GPString",
            parameterType="Required",
            direction="Input")
        param2.value = "orcl"  # Oracle服务名
        
        # 参数4: 用户名
        param3 = arcpy.Parameter(
            displayName="User Name",
            name="user_name",
            datatype="GPString",
            parameterType="Required",
            direction="Input")
        param3.value = "your_username"
        
        # 参数5: 密码
        param4 = arcpy.Parameter(
            displayName="Password",
            name="password",
            datatype="GPStringHidden",
            parameterType="Required",
            direction="Input")
        
        # 参数6: 要素类名称
        param5 = arcpy.Parameter(
            displayName="Feature Class Name",
            name="feature_class_name",
            datatype="GPString",
            parameterType="Required",
            direction="Input")
        param5.value = "SYQZD_2024"
        
        # 参数7: 区县代码
        param6 = arcpy.Parameter(
            displayName="County Code (QXDM)",
            name="county_code",
            datatype="GPString",
            parameterType="Required",
            direction="Input")
        param6.value = ""
        
        # 参数8: 批次大小
        param7 = arcpy.Parameter(
            displayName="Batch Size",
            name="batch_size",
            datatype="GPLong",
            parameterType="Required",
            direction="Input")
        param7.value = 10000
        
        # 参数9: 版本名称（可选）
        param8 = arcpy.Parameter(
            displayName="Version Name (Optional)",
            name="version_name",
            datatype="GPString",
            parameterType="Optional",
            direction="Input")
        
        # 参数10: 输出信息
        param9 = arcpy.Parameter(
            displayName="Output Message",
            name="output_message",
            datatype="GPString",
            parameterType="Derived",
            direction="Output")
        
        return [param0, param1, param2, param3, param4, param5, param6, param7, param8, param9]

    def isLicensed(self):
        """Set whether tool is licensed to execute."""
        return True

    def updateParameters(self, parameters):
        """Modify the values and properties of parameters before internal validation."""
        return

    def updateMessages(self, parameters):
        """Modify the messages created by internal validation for each tool parameter."""
        if parameters[7].value is not None and parameters[7].value <= 0:
            parameters[7].setErrorMessage("Batch size must be greater than 0")
        return

    def createDatabaseConnection(self, platform, server_ip, instance_name, user_name, password, version_name=None):
        """创建临时数据库连接文件"""
        try:
            # 创建临时文件夹
            temp_folder = arcpy.env.scratchFolder
            if not os.path.exists(temp_folder):
                os.makedirs(temp_folder)
            
            # 生成唯一的连接文件名
            connection_file = os.path.join(temp_folder, f"temp_sde_connection_{os.getpid()}.sde")
            
            # 根据数据库平台构建连接字符串
            if platform == "Oracle":
                # Oracle连接
                instance = instance_name  # Oracle服务名
                
                # 创建数据库连接
                arcpy.management.CreateDatabaseConnection(
                    temp_folder,
                    os.path.basename(connection_file),
                    "ORACLE",
                    server_ip,
                    "DATABASE_AUTH",
                    user_name,
                    password,
                    "SAVE_USERNAME",
                    instance,
                    version_name
                )
                
            elif platform == "SQL Server":
                # SQL Server连接
                arcpy.management.CreateDatabaseConnection(
                    temp_folder,
                    os.path.basename(connection_file),
                    "SQL_SERVER",
                    server_ip,
                    "DATABASE_AUTH",
                    user_name,
                    password,
                    "SAVE_USERNAME",
                    instance_name
                )
            
            arcpy.AddMessage(f"已创建临时数据库连接文件: {connection_file}")
            return connection_file
            
        except Exception as e:
            arcpy.AddError(f"创建数据库连接失败: {str(e)}")
            raise

    def execute(self, parameters, messages):
        """The source code of the tool."""
        
        arcpy.env.overwriteOutput = True
        
        try:
            # 获取输入参数
            database_platform = parameters[0].valueAsText
            server_ip = parameters[1].valueAsText
            instance_name = parameters[2].valueAsText
            user_name = parameters[3].valueAsText
            password = parameters[4].valueAsText
            feature_class_name = parameters[5].valueAsText
            county_code = parameters[6].valueAsText
            batch_size = parameters[7].value
            version_name = parameters[8].valueAsText if parameters[8].value else None
            
            # 验证必要参数
            if not all([server_ip, instance_name, user_name, password]):
                raise Exception("服务器IP、实例名、用户名和密码为必填参数")
            
            # 创建临时数据库连接
            arcpy.AddMessage("正在创建数据库连接...")
            sde_connection = self.createDatabaseConnection(
                database_platform, server_ip, instance_name, 
                user_name, password, version_name
            )
            
            # 构建完整的要素类路径
            feature_class_path = os.path.join(sde_connection, feature_class_name)
            
            # 验证要素类是否存在
            arcpy.AddMessage(f"正在验证要素类: {feature_class_name}")
            if not arcpy.Exists(feature_class_path):
                raise Exception(f"要素类不存在: {feature_class_path}")
            
            # 创建临时要素图层
            temp_layer = "Temp_Selection_Layer"
            arcpy.management.MakeFeatureLayer(
                feature_class_path,
                temp_layer
            )
            
            total_deleted = 0
            iteration = 0
            
            arcpy.AddMessage(f"开始批量删除操作，区县代码: {county_code}, 批次大小: {batch_size}")
            
            while True:
                iteration += 1
                arcpy.AddMessage(f"正在处理第 {iteration} 批次...")
                
                # 构建查询条件
                where_clause = f"QXDM = '{county_code}'"
                if database_platform == "Oracle":
                    where_clause += f" AND ROWNUM <= {batch_size}"
                else:
                    # 其他数据库使用TOP或LIMIT
                    where_clause += f" AND 1=1"  # 可以根据具体数据库调整
                
                # 按属性选择要素
                arcpy.management.SelectLayerByAttribute(
                    temp_layer,
                    "NEW_SELECTION",
                    where_clause
                )
                
                # 获取选择集数量
                count_result = arcpy.management.GetCount(temp_layer)
                selected_count = int(count_result.getOutput(0))
                
                if selected_count > 0:
                    # 执行删除操作
                    arcpy.management.DeleteFeatures(temp_layer)
                    total_deleted += selected_count
                    
                    message = f"第 {iteration} 批次成功删除 {selected_count} 个满足条件的要素。累计删除: {total_deleted}"
                    arcpy.AddMessage(message)
                    
                    # 如果删除的数量小于批次大小，说明没有更多数据了
                    if selected_count < batch_size:
                        arcpy.AddMessage("已处理完所有符合条件的要素。")
                        break
                else:
                    arcpy.AddMessage("未找到满足条件的要素。删除操作完成。")
                    break
                    
            # 设置输出参数
            parameters[9].value = f"删除操作完成。总共删除 {total_deleted} 个要素。"
            
            arcpy.AddMessage(f"操作成功完成！总共删除 {total_deleted} 个要素。")
            
        except arcpy.ExecuteError:
            error_messages = arcpy.GetMessages(2)
            arcpy.AddError(f"ArcGIS工具执行错误: {error_messages}")
            raise
            
        except Exception as e:
            arcpy.AddError(f"发生错误: {str(e)}")
            raise
            
        finally:
            # 清理临时资源
            if 'temp_layer' in locals():
                try:
                    arcpy.management.Delete(temp_layer)
                    arcpy.AddMessage("已清理临时图层。")
                except:
                    pass
            
            # 清理临时连接文件
            if 'sde_connection' in locals() and os.path.exists(sde_connection):
                try:
                    os.remove(sde_connection)
                    arcpy.AddMessage("已清理临时连接文件。")
                except:
                    pass
        
        return