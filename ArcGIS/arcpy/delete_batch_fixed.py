# -*- coding: utf-8 -*-
import arcpy
import sys
import time

try:
    # 获取参数
    input_fc = arcpy.GetParameterAsText(0)
    where_sql = arcpy.GetParameterAsText(1)
    
    if not input_fc or not arcpy.Exists(input_fc):
        arcpy.AddError("Invalid input")
        sys.exit(1)
    
    if not where_sql:
        arcpy.AddError("WHERE clause required")
        sys.exit(1)
    
    arcpy.AddMessage("Input: " + input_fc)
    arcpy.AddMessage("WHERE: " + where_sql)
    
    start = time.time()
    
    # 批量删除方法
    layer_name = "delete_layer"
    arcpy.MakeFeatureLayer_management(input_fc, layer_name, where_sql)
    result = arcpy.GetCount_management(layer_name)
    count = int(result[0])
    
    if count > 0:
        arcpy.AddMessage("Deleting " + str(count) + " features...")
        arcpy.DeleteFeatures_management(layer_name)
    else:
        arcpy.AddMessage("No features to delete")
    
    arcpy.Delete_management(layer_name)
    
    elapsed = time.time() - start
    arcpy.AddMessage("Deleted " + str(count) + " features in " + str(round(elapsed, 2)) + " seconds")
    
    if elapsed > 0:
        speed = int(count/elapsed)
        arcpy.AddMessage("Speed: " + str(speed) + " features/sec")
    
    arcpy.AddMessage("Done!")

except Exception as e:
    arcpy.AddError("Error: " + str(e))
    sys.exit(1)

