/** Tipos aceptados por el servidor. */
export const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
export const DOCUMENT_TYPES_ACCEPT = 'image/jpeg,image/png,image/webp,application/pdf';
export const MAX_UPLOAD_BYTES = 8 * 1024 * 1024;

/**
 * Reduce las fotos antes de subirlas (las de los celulares pesan varios MB):
 * máximo 1600 px por lado y JPEG de buena calidad. Los PDF se envían sin cambios.
 */
export async function prepareUpload(file: File, maxSide = 1600, quality = 0.82): Promise<File> {
  if (!IMAGE_TYPES.includes(file.type) && !/\.(jpe?g|png|webp|heic|heif)$/i.test(file.name)) {
    return file;
  }

  try {
    const bitmap = await loadImage(file);
    const scale = Math.min(1, maxSide / Math.max(bitmap.width, bitmap.height));
    const width = Math.round(bitmap.width * scale);
    const height = Math.round(bitmap.height * scale);
    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;
    const context = canvas.getContext('2d');
    if (!context) {
      return file;
    }

    context.fillStyle = '#fff';
    context.fillRect(0, 0, width, height);
    context.drawImage(bitmap, 0, 0, width, height);
    if ('close' in bitmap && typeof bitmap.close === 'function') {
      bitmap.close();
    }

    const blob = await new Promise<Blob | null>((resolve) =>
      canvas.toBlob(resolve, 'image/jpeg', quality),
    );
    if (!blob || (blob.size >= file.size && IMAGE_TYPES.includes(file.type))) {
      return file;
    }

    const name = file.name.replace(/\.[^.]+$/, '') + '.jpg';
    return new File([blob], name, { type: 'image/jpeg', lastModified: Date.now() });
  } catch {
    return file;
  }
}

async function loadImage(file: File): Promise<ImageBitmap | HTMLImageElement> {
  if (typeof createImageBitmap === 'function') {
    try {
      return await createImageBitmap(file, { imageOrientation: 'from-image' });
    } catch {
      // Algunos WebView antiguos no aceptan opciones: se intenta con <img>.
    }
  }

  const url = URL.createObjectURL(file);
  try {
    const image = new Image();
    image.src = url;
    await image.decode();
    return image;
  } finally {
    URL.revokeObjectURL(url);
  }
}

export async function prepareUploads(files: FileList | File[] | null | undefined): Promise<File[]> {
  const list = files ? Array.from(files) : [];
  return Promise.all(list.map((file) => prepareUpload(file)));
}

/** Separa las fotos aceptadas de las que pasan del límite de cantidad o de tamaño. */
export function limitUploads(
  files: File[],
  room: number,
): { accepted: File[]; tooLarge: number; overLimit: number } {
  const sized = files.filter((file) => file.size <= MAX_UPLOAD_BYTES);
  const accepted = sized.slice(0, Math.max(0, room));
  return {
    accepted,
    tooLarge: files.length - sized.length,
    overLimit: sized.length - accepted.length,
  };
}
