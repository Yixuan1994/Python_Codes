import arcpy
import os

class Toolbox(object):
    def __init__(self):
        self.label = "要素删除工具箱"
        self.alias = "FeatureDelete"
        self.tools = [DeleteFeaturesByExpression]

class DeleteFeaturesByExpression(object):
    def __init__(self):
        self.label = "按表达式删除要素"
        self.description = "根据SQL表达式删除要素类或图层中的要素"
        self.canRunInBackground = False

    def getParameterInfo(self):
        params = []
        
        # 参数0: 输入要素类或图层（支持两者）
        param0 = arcpy.Parameter(
            displayName="输入要素类或图层",
            name="input_features",
            datatype=["GPFeatureLayer", "DEFeatureClass"],  # 支持图层和要素类
            parameterType="Required",
            direction="Input")
        
        # 参数1: 条件表达式
        param1 = arcpy.Parameter(
            displayName="条件表达式",
            name="where_expression",
            datatype="GPSQLExpression",
            parameterType="Required",
            direction="Input")
        
        # 参数2: 输出信息
        param2 = arcpy.Parameter(
            displayName="输出信息",
            name="output_message",
            datatype="GPString",
            parameterType="Derived",
            direction="Output")
        
        return [param0, param1, param2]

    def isLicensed(self):
        return True

    def updateParameters(self, parameters):
        """设置表达式参数的依赖关系"""
        if parameters[0].value:
            # 当输入参数有值时，设置表达式参数的要素类属性
            parameters[1].parameterDependencies = [parameters[0].name]
        return

    def updateMessages(self, parameters):
        """验证参数"""
        # 验证表达式是否为空
        if parameters[1].value:
            expression = parameters[1].valueAsText.strip()
            if not expression:
                parameters[1].setErrorMessage("条件表达式不能为空")
        
        # 验证输入是否存在
        if parameters[0].value:
            if not arcpy.Exists(parameters[0].value):
                parameters[0].setErrorMessage("输入要素类或图层不存在")
        
        return

    def execute(self, parameters, messages):
        """执行删除操作"""
        arcpy.env.overwriteOutput = True
        
        # 获取参数
        input_features = parameters[0].valueAsText
        where_expression = parameters[1].valueAsText
        
        arcpy.AddMessage("开始执行要素删除操作")
        arcpy.AddMessage(f"输入要素: {input_features}")
        arcpy.AddMessage(f"条件表达式: {where_expression}")
        
        temp_layer = None
        original_is_layer = False
        
        try:
            # 验证输入是否存在
            if not arcpy.Exists(input_features):
                raise Exception(f"输入要素不存在: {input_features}")
            
            # 判断输入是要素类还是图层
            desc = arcpy.Describe(input_features)
            if hasattr(desc, "featureClass"):
                # 输入是图层，可以直接使用
                temp_layer = input_features
                original_is_layer = True
                arcpy.AddMessage("输入是要素图层")
            else:
                # 输入是要素类，需要创建临时图层
                temp_layer = "in_memory_temp_layer"
                arcpy.management.MakeFeatureLayer(input_features, temp_layer)
                arcpy.AddMessage("输入是要素类，已创建临时图层")
            
            # 按表达式选择要素
            arcpy.management.SelectLayerByAttribute(temp_layer, "NEW_SELECTION", where_expression)
            
            # 获取满足条件的要素数量
            count_result = arcpy.management.GetCount(temp_layer)
            selected_count = int(count_result.getOutput(0))
            arcpy.AddMessage(f"找到 {selected_count} 个满足条件的要素")
            
            if selected_count == 0:
                result_message = "没有找到满足条件的要素，无需删除"
                parameters[2].value = result_message
                arcpy.AddMessage(result_message)
                return
            
            # 执行删除
            arcpy.AddMessage("正在删除要素...")
            arcpy.management.DeleteFeatures(temp_layer)
            
            # 设置输出结果
            result_message = f"成功删除 {selected_count} 个要素。表达式: {where_expression}"
            parameters[2].value = result_message
            
            arcpy.AddMessage("删除操作完成!")
            arcpy.AddMessage(f"删除要素总数: {selected_count}")
            
        except arcpy.ExecuteError:
            error_msg = arcpy.GetMessages(2)
            arcpy.AddError(f"ArcGIS工具执行错误: {error_msg}")
            parameters[2].value = f"执行失败: {error_msg}"
            raise
            
        except Exception as e:
            arcpy.AddError(f"执行过程中发生错误: {str(e)}")
            parameters[2].value = f"执行失败: {str(e)}"
            raise
            
        finally:
            # 清理临时资源（只清理我们创建的临时图层）
            if not original_is_layer and temp_layer and arcpy.Exists(temp_layer):
                try:
                    arcpy.management.Delete(temp_layer)
                    arcpy.AddMessage("已清理临时资源")
                except:
                    arcpy.AddWarning("清理临时资源时发生警告")