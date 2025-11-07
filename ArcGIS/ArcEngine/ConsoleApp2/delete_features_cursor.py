# -*- coding: utf-8 -*-
"""
工具名称：按条件删除要素（UpdateCursor版）
描述：根据SQL Where表达式删除要素类中的要素
使用UpdateCursor方法，效率更高
"""

import arcpy
import sys

# 设置环境变量
arcpy.env.overwriteOutput = True

# 从ArcMap工具箱获取外部参数
input_feature_class = arcpy.GetParameterAsText(0)  # 要素类
where_clause = arcpy.GetParameterAsText(1)  # SQL查询条件

try:
    # 参数验证
    if not input_feature_class:
        arcpy.AddError("错误：未提供输入要素类")
        sys.exit(1)
    
    if not arcpy.Exists(input_feature_class):
        arcpy.AddError("错误：输入要素类不存在 - {0}".format(input_feature_class))
        sys.exit(1)
    
    # 显示开始信息
    arcpy.AddMessage("=" * 50)
    arcpy.AddMessage("开始执行按条件删除要素（UpdateCursor版）")
    arcpy.AddMessage("输入要素类: {0}".format(input_feature_class))
    arcpy.AddMessage("WHERE条件: {0}".format(where_clause if where_clause else "未提供"))
    arcpy.AddMessage("=" * 50)
    
    # 安全检查：如果没有WHERE条件
    if not where_clause or where_clause.strip() == "":
        arcpy.AddError("错误：必须提供WHERE条件。如果要删除所有要素，请使用 '1=1'")
        sys.exit(1)
    
    # 首先计算符合条件的要素数量
    arcpy.AddMessage("正在统计符合条件的要素...")
    
    # 创建临时图层来计数
    temp_layer = "Temp_Count_Layer"
    arcpy.management.MakeFeatureLayer(input_feature_class, temp_layer, where_clause)
    count_result = arcpy.management.GetCount(temp_layer)
    total_to_delete = int(count_result[0])
    arcpy.management.Delete(temp_layer)
    
    if total_to_delete == 0:
        arcpy.AddMessage("没有找到符合条件的要素")
        arcpy.AddMessage("工具执行完成")
        sys.exit(0)
    
    arcpy.AddMessage("找到 {0} 个符合条件的要素，开始删除...".format(total_to_delete))
    
    # 使用UpdateCursor删除要素
    delete_count = 0
    
    with arcpy.da.UpdateCursor(input_feature_class, ["OID@"], where_clause) as cursor:
        for row in cursor:
            cursor.deleteRow()
            delete_count += 1
            
            # 每100个要素报告一次进度
            if delete_count % 100 == 0:
                arcpy.AddMessage("  已删除 {0}/{1} 个要素...".format(delete_count, total_to_delete))
    
    arcpy.AddMessage("成功删除 {0} 个要素".format(delete_count))
    
    # 设置输出参数
    arcpy.SetParameter(2, delete_count)
    
    arcpy.AddMessage("=" * 50)
    arcpy.AddMessage("工具执行完成！")
    arcpy.AddMessage("=" * 50)
    
except arcpy.ExecuteError:
    # 处理ArcGIS错误
    arcpy.AddError("ArcGIS执行错误:")
    arcpy.AddError(arcpy.GetMessages(2))
    sys.exit(1)
    
except Exception as e:
    # 处理其他Python错误
    arcpy.AddError("Python错误: {0}".format(str(e)))
    import traceback
    arcpy.AddError(traceback.format_exc())
    sys.exit(1)
