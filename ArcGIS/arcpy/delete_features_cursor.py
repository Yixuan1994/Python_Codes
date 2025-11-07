# -*- coding: utf-8 -*-
import arcpy
import sys
import os

arcpy.env.overwriteOutput = True

input_fc = arcpy.GetParameterAsText(0)
where_sql = arcpy.GetParameterAsText(1)

try:
    if not input_fc:
        arcpy.AddError("No input")
        sys.exit(1)
    
    # 添加更详细的存在性检查
    try:
        if not arcpy.Exists(input_fc):
            arcpy.AddError("Input does not exist: " + str(input_fc))
            sys.exit(1)
    except Exception as e:
        arcpy.AddError("Error checking existence: " + str(e))
        sys.exit(1)
    
    arcpy.AddMessage("Processing: " + input_fc)
    arcpy.AddMessage("WHERE: " + where_sql)
    
    if not where_sql:
        arcpy.AddError("WHERE clause required")
        sys.exit(1)
    
    # 使用 SearchCursor 先验证查询
    try:
        test_cursor = arcpy.da.SearchCursor(input_fc, ["OID@"], where_sql)
        test_row = next(test_cursor, None)
        del test_cursor
        if not test_row:
            arcpy.AddMessage("No features found with WHERE clause")
            sys.exit(0)
    except Exception as e:
        arcpy.AddError("Error validating WHERE clause: " + str(e))
        sys.exit(1)
    
    # 改用 DeleteFeatures 工具而不是游标删除
    try:
        # 创建临时图层
        temp_lyr = "delete_lyr_" + str(os.getpid())
        arcpy.MakeFeatureLayer_management(input_fc, temp_lyr, where_sql)
        
        # 获取数量
        result = arcpy.GetCount_management(temp_lyr)
        total = int(result[0])
        arcpy.AddMessage("Found " + str(total) + " features to delete")
        
        if total > 0:
            # 使用 DeleteFeatures 工具
            arcpy.DeleteFeatures_management(temp_lyr)
            arcpy.AddMessage("Deleted " + str(total) + " features")
        
        # 清理
        arcpy.Delete_management(temp_lyr)
        
        try:
            arcpy.SetParameter(2, total)
        except:
            pass
            
    except Exception as e:
        arcpy.AddError("Error during deletion: " + str(e))
        sys.exit(1)
    
    arcpy.AddMessage("Done")
    
except Exception as e:
    arcpy.AddError("Unexpected error: " + str(e))
    msg = arcpy.GetMessages(2)
    if msg:
        arcpy.AddError("ArcPy messages: " + msg)
    sys.exit(1)