shader_type sky;
#include "water_air.gdshaderinc"
void sky() { COLOR = air_sky(EYEDIR.y < 0.0 ? normalize(vec3(EYEDIR.x, 0.0, EYEDIR.z)) : EYEDIR, AT_CUBEMAP_PASS ? 3 : 5); }
