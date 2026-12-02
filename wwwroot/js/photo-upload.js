// FilePond photo upload (venue application and venue details)
// storeAsFile: photos go with the normal form submit as NewPhotos
const photoInput = document.querySelector("[data-photo-input]");

if (photoInput) {
    FilePond.registerPlugin(FilePondPluginImagePreview, FilePondPluginFileValidateType, FilePondPluginFileValidateSize);

    FilePond.create(photoInput, {
        storeAsFile: true,
        allowMultiple: true,
        maxFiles: Number(photoInput.dataset.maxFiles),
        acceptedFileTypes: ["image/jpeg", "image/png", "image/webp"],
        maxFileSize: photoInput.dataset.maxFileSize,
        credits: false,
        imagePreviewHeight: 140,
        labelIdle: photoInput.dataset.labelIdle || 'Drag & drop your photos or <span class="filepond--label-action">browse</span>',
        labelFileTypeNotAllowed: "Only JPG, PNG or WebP",
        fileValidateTypeLabelExpectedTypes: "",
        labelMaxFileSizeExceeded: "File is too large",
        labelMaxFileSize: "Maximum size is {filesize}"
    });
}
