extends SceneTree
# Makes Commet.res, a font for any text in any game, from its atlas (a distance field, so it's sharp at any size and can have
# outlines). It has English letters, digits and signs; the atlas has no % @ $, and more kana and kanji. For another character:
# add where it is in the atlas, in pixels (a point in each of its parts), then
#   godot --headless --path . -s res://Assets/Fonts/make_commet_font.gd

const ATLAS := "res://Assets/Fonts/Fight_Commet_B_SDF Atlas.png"
const FONT := "res://Assets/Fonts/Commet.res"
const GLYPHS := {
	"0": [Vector2i(325, 195)],
	"1": [Vector2i(364, 35)],
	"2": [Vector2i(333, 230)],
	"3": [Vector2i(364, 68)],
	"4": [Vector2i(350, 198)],
	"5": [Vector2i(334, 266)],
	"6": [Vector2i(335, 300)],
	"7": [Vector2i(358, 234)],
	"8": [Vector2i(358, 267)],
	"9": [Vector2i(343, 334)],
	"A": [Vector2i(359, 368)],
	"B": [Vector2i(368, 336)],
	"C": [Vector2i(372, 400)],
	"D": [Vector2i(384, 368)],
	"E": [Vector2i(369, 436), Vector2i(376, 431)],
	"F": [Vector2i(392, 405), Vector2i(398, 399)],
	"G": [Vector2i(389, 464)],
	"H": [Vector2i(391, 496)],
	"I": [Vector2i(353, 134)],
	"J": [Vector2i(135, 459)],
	"K": [Vector2i(315, 28)],
	"L": [Vector2i(412, 464)],
	"M": [Vector2i(308, 66), Vector2i(313, 60), Vector2i(317, 64)],
	"N": [Vector2i(307, 132)],
	"O": [Vector2i(324, 100)],
	"P": [Vector2i(339, 68)],
	"Q": [Vector2i(134, 424)],
	"R": [Vector2i(341, 36)],
	"S": [Vector2i(332, 164)],
	"T": [Vector2i(332, 132)],
	"U": [Vector2i(349, 100)],
	"V": [Vector2i(396, 432)],
	"W": [Vector2i(342, 436), Vector2i(347, 431), Vector2i(352, 428)],
	"X": [Vector2i(364, 464)],
	"Y": [Vector2i(135, 494)],
	"Z": [Vector2i(366, 496)],
	"a": [Vector2i(430, 39)],
	"b": [Vector2i(212, 461)],
	"c": [Vector2i(422, 147)],
	"d": [Vector2i(169, 391)],
	"e": [Vector2i(422, 121)],
	"f": [Vector2i(194, 392)],
	"g": [Vector2i(374, 121)],
	"h": [Vector2i(214, 495)],
	"i": [Vector2i(354, 158), Vector2i(352, 169)],
	"j": [Vector2i(158, 450), Vector2i(157, 462)],
	"k": [Vector2i(193, 426)],
	"l": [Vector2i(109, 64)],
	"m": [Vector2i(376, 149)],
	"n": [Vector2i(436, 94)],
	"o": [Vector2i(438, 69)],
	"p": [Vector2i(388, 92)],
	"q": [Vector2i(398, 121)],
	"r": [Vector2i(498, 416)],
	"s": [Vector2i(454, 42)],
	"t": [Vector2i(499, 470)],
	"u": [Vector2i(454, 17)],
	"v": [Vector2i(477, 166)],
	"w": [Vector2i(388, 64)],
	"x": [Vector2i(406, 39)],
	"y": [Vector2i(411, 92)],
	"z": [Vector2i(445, 152)],
	"+": [Vector2i(414, 64)],
	"-": [Vector2i(136, 8)],
	"–": [Vector2i(112, 7)],
	"=": [Vector2i(341, 6), Vector2i(340, 12)],
	"<": [Vector2i(500, 498)],
	">": [Vector2i(500, 442)],
	"/": [Vector2i(289, 27)],
	"*": [Vector2i(231, 12)],
	"#": [Vector2i(347, 400)],
	"&": [Vector2i(307, 164)],
	".": [Vector2i(212, 10)],
	",": [Vector2i(500, 223)],
	":": [Vector2i(499, 303), Vector2i(498, 312)],
	"…": [Vector2i(178, 9), Vector2i(187, 9), Vector2i(196, 9)],
	"!": [Vector2i(384, 32), Vector2i(382, 43)],
	"?": [Vector2i(361, 297), Vector2i(358, 310)],
	"\"": [Vector2i(498, 330), Vector2i(502, 330)],
	"'": [Vector2i(498, 330)],
	"(": [Vector2i(158, 494)],
	")": [Vector2i(80, 167)],
	"[": [Vector2i(10, 493)],
	"]": [Vector2i(11, 456)],
	"{": [Vector2i(10, 418)],
	"}": [Vector2i(11, 382)],
}
# How far these go below the line the others stand on, and the ones that hang from the top or are in the middle of a line
const BELOW := { "g": 2, "p": 2, "q": 2, "y": 2, "j": 3, "J": 2, "Y": 2, "Q": 2, ",": 3 }
const HANGING := "\"'*"
const MIDDLE := "+-–=<>()[]{}"
# Pixels in the atlas over which the field goes from outside to inside
const RANGE := 12
# The field around a glyph, needed for smooth edges and outlines
const PADDING := 6
const FONT_SIZE := 30
const CAPITALS := 21.0
const GAP := 1.0
const SPACE := 7.0
# The room a line of glyphs takes in the font's own image
const ROW := 38

func _init() -> void:
	var atlas := Image.load_from_file(ProjectSettings.globalize_path(ATLAS))
	atlas.convert(Image.FORMAT_RGBA8)
	var font := FontFile.new()
	font.font_name = "Commet"
	font.multichannel_signed_distance_field = true
	font.msdf_pixel_range = RANGE
	font.msdf_size = FONT_SIZE
	font.fixed_size = 0
	font.generate_mipmaps = false
	# Capitals and digits are in the middle of a line
	font.set_cache_ascent(0, FONT_SIZE, (FONT_SIZE + CAPITALS) / 2)
	font.set_cache_descent(0, FONT_SIZE, (FONT_SIZE - CAPITALS) / 2)

	var size := Vector2i(FONT_SIZE, 0)
	var image := Image.create_empty(512, 256, false, Image.FORMAT_RGBA8)
	image.fill(Color(0, 0, 0, 1))
	var place := Vector2i.ZERO
	for character: String in GLYPHS:
		var glyph := Rect2i()
		for part: Vector2i in GLYPHS[character]:
			var found := bounds(atlas, part)
			assert(found.has_area(), "Nothing at " + character)
			glyph = found if not glyph.has_area() else glyph.merge(found)
		var field := glyph.grow(PADDING)
		if place.x + field.size.x > image.get_width(): place = Vector2i(0, place.y + ROW)
		for y in field.size.y:
			for x in field.size.x:
				var at := field.position + Vector2i(x, y)
				if not Rect2i(Vector2i.ZERO, atlas.get_size()).has_point(at): continue
				var distance := atlas.get_pixelv(at).a
				image.set_pixelv(place + Vector2i(x, y), Color(distance, distance, distance, 1))
		var code := character.unicode_at(0)
		var top := float(BELOW.get(character, 0) - glyph.size.y)
		if character in HANGING: top = -CAPITALS
		elif character in MIDDLE: top = -(CAPITALS + glyph.size.y) / 2
		font.set_glyph_advance(0, FONT_SIZE, code, Vector2(glyph.size.x + GAP, 0))
		font.set_glyph_offset(0, size, code, Vector2(-PADDING, top - PADDING))
		font.set_glyph_size(0, size, code, field.size)
		font.set_glyph_uv_rect(0, size, code, Rect2(place, field.size))
		font.set_glyph_texture_idx(0, size, code, 0)
		place.x += field.size.x
	font.set_glyph_advance(0, FONT_SIZE, " ".unicode_at(0), Vector2(SPACE, 0))
	font.set_glyph_size(0, size, " ".unicode_at(0), Vector2.ZERO)
	font.set_texture_image(0, size, 0, image)
	print("Commet.res: ", error_string(ResourceSaver.save(font, FONT, ResourceSaver.FLAG_COMPRESS)))
	quit()

# The box of the shape around point
func bounds(atlas: Image, point: Vector2i) -> Rect2i:
	var start := Vector2i(-1, -1)
	for radius in 6:
		for y in range(-radius, radius + 1):
			for x in range(-radius, radius + 1):
				if start.x < 0 and Rect2i(Vector2i.ZERO, atlas.get_size()).has_point(point + Vector2i(x, y)) and atlas.get_pixelv(point + Vector2i(x, y)).a >= 0.5: start = point + Vector2i(x, y)
	if start.x < 0: return Rect2i()
	var box := Rect2i(start, Vector2i.ONE)
	var seen := {start: true}
	var open: Array[Vector2i] = [start]
	while not open.is_empty():
		var at: Vector2i = open.pop_back()
		box = box.merge(Rect2i(at, Vector2i.ONE))
		for step: Vector2i in [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]:
			var next := at + step
			if not seen.has(next) and Rect2i(Vector2i.ZERO, atlas.get_size()).has_point(next) and atlas.get_pixelv(next).a >= 0.5:
				seen[next] = true
				open.append(next)
	return box
