# -*- coding: utf-8 -*-
import arcpy
import sys
import time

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

# 批量删除方法 - 最快
temp_lyr = "del_lyr"
arcpy.MakeFeatureLayer_management(input_fc, temp_lyr, where_sql)
count = int(arcpy.GetCount_management(temp_lyr)[0])

if count > 0:
    arcpy.AddMessage("Deleting " + str(count) + " features...")
    arcpy.DeleteFeatures_management(temp_lyr)
else:
    arcpy.AddMessage("No features to delete")

arcpy.Delete_management(temp_lyr)

elapsed = time.time() - start
arcpy.AddMessage("Deleted " + str(count) + " features in " + str(round(elapsed, 2)) + " seconds")

if elapsed > 0:
    arcpy.AddMessage("Speed: " + str(int(count/elapsed)) + " features/sec")

arcpy.AddMessage("Done!")

