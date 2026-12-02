document.querySelectorAll(".gallery-slot select").forEach(select => {
    select.addEventListener("change", () => {
        const image = select.parentElement.querySelector("img");
        const url = select.selectedOptions[0]?.dataset.photo;
        image.hidden = !url;
        if (url) image.src = url;
        else image.removeAttribute("src");
    });
});
