-- Word çıktısında ekran görüntülerini sayfa genişliğine sığdırır.
function Image(img)
  if not img.attributes.width then img.attributes.width = '16cm' end
  return img
end
