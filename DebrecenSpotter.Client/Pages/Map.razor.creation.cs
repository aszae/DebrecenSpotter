using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DebrecenSpotter.Client.Extensions;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace DebrecenSpotter.Client.Pages;

public partial class Map
{
    private bool showSpottingForm;
    private bool showSightForm;
    private bool isCreateMenuOpen;
    private bool isPickingLocation;
    private bool isPickingSpottingLocation;
    private bool isGettingLocation;
    private int locationRequestVersion;
    private bool showSpottingMapPicker;
    private bool hasSpottingLocation;
    private bool showSpottingCoordinateFields;
    private bool isSubmittingCreate;
    private string? createFormError;
    private string? spottingLocationHint;
    private string? sightLocationHint;
    private string newSpottingDescription = string.Empty;
    private double? newSpottingLatitude;
    private double? newSpottingLongitude;
    private SelectedImage? newSpottingImage;
    private string newSightName = string.Empty;
    private string newSightDescription = string.Empty;
    private double? newSightLatitude;
    private double? newSightLongitude;
    private SelectedImage? newSightImage;

    private const long MaxImageSize = 10 * 1024 * 1024;
    private const double MinSpottingLatitude = 47.3;
    private const double MaxSpottingLatitude = 47.8;
    private const double MinSpottingLongitude = 21.2;
    private const double MaxSpottingLongitude = 22.0;
    private const double MinSightLatitude = 47.0;
    private const double MaxSightLatitude = 48.0;
    private const double MinSightLongitude = 21.0;
    private const double MaxSightLongitude = 23.0;

    private string SpottingLatitudeDisplay => newSpottingLatitude?.ToString("G", CultureInfo.InvariantCulture) ?? string.Empty;
    private string SpottingLongitudeDisplay => newSpottingLongitude?.ToString("G", CultureInfo.InvariantCulture) ?? string.Empty;

    private async Task OpenSpottingForm()
    {
        CloseDetails();
        isMapFilterMenuOpen = false;
        isCreateMenuOpen = false;
        createFormError = null;
        ResetSpottingFormData();
        showSightForm = false;
        showSpottingForm = true;
        await RequestSpottingLocationAsync();
    }

    private Task RequestSpottingLocationAsync() =>
        RequestDeviceLocationAsync(location =>
        {
            if (location is null)
            {
                showSpottingMapPicker = true;
                spottingLocationHint = "Device location is unavailable. Choose a location on the map.";
            }
            else if (!IsWithinRange(location.Latitude, MinSpottingLatitude, MaxSpottingLatitude) ||
                     !IsWithinRange(location.Longitude, MinSpottingLongitude, MaxSpottingLongitude))
            {
                showSpottingMapPicker = true;
                spottingLocationHint = "Your device location is outside the supported Debrecen area.";
            }
            else
            {
                newSpottingLatitude = location.Latitude;
                newSpottingLongitude = location.Longitude;
                hasSpottingLocation = true;
                showSpottingMapPicker = true;
            }
        });

    private async Task<DeviceLocation?> GetDeviceLocationAsync()
    {
        try
        {
            return await JS.InvokeAsync<DeviceLocation?>("debrecenMap.getCurrentLocation");
        }
        catch (JSException)
        {
            return null;
        }
    }

    private async Task OpenSightForm()
    {
        CloseDetails();
        isMapFilterMenuOpen = false;
        isCreateMenuOpen = false;
        createFormError = null;
        ResetSightFormData();
        showSpottingForm = false;
        showSightForm = true;
        await RequestSightLocationAsync();
    }

    private Task RequestSightLocationAsync() =>
        RequestDeviceLocationAsync(location =>
        {
            if (location is null)
            {
                sightLocationHint = "Device location is unavailable. Choose a location on the map or enter coordinates.";
            }
            else if (!IsWithinRange(location.Latitude, MinSightLatitude, MaxSightLatitude) ||
                     !IsWithinRange(location.Longitude, MinSightLongitude, MaxSightLongitude))
            {
                sightLocationHint = "Your device location is outside the supported area. Choose a location on the map or enter coordinates.";
            }
            else
            {
                newSightLatitude = location.Latitude;
                newSightLongitude = location.Longitude;
            }
        });

    private async Task RequestDeviceLocationAsync(Action<DeviceLocation?> handleLocation)
    {
        isGettingLocation = true;
        var requestVersion = ++locationRequestVersion;
        try
        {
            var location = await GetDeviceLocationAsync();
            if (requestVersion == locationRequestVersion)
            {
                handleLocation(location);
            }
        }
        finally
        {
            if (requestVersion == locationRequestVersion)
            {
                isGettingLocation = false;
            }
        }
    }

    private void CancelPendingLocationRequest()
    {
        locationRequestVersion++;
        isGettingLocation = false;
    }

    private static bool IsWithinRange(double value, double minimum, double maximum) =>
        double.IsFinite(value) && value >= minimum && value <= maximum;

    private void ToggleCreateMenu()
    {
        isCreateMenuOpen = !isCreateMenuOpen;
        if (isCreateMenuOpen)
        {
            isMapFilterMenuOpen = false;
        }
    }

    private void CloseCreateForm()
    {
        if (isSubmittingCreate) return;

        CancelPendingLocationRequest();
        ResetCreateFormVisibility();
    }

    private void ResetCreateFormVisibility()
    {
        isCreateMenuOpen = false;
        showSpottingForm = false;
        showSightForm = false;
        createFormError = null;
    }

    private void DismissLoadError() => loadError = null;

    private void OpenLeaderboards() => Navigation.NavigateTo("/leaderboards");

    private async Task SelectSpottingImage(InputFileChangeEventArgs args)
    {
        newSpottingImage = null;
        if (args.File.Size > MaxImageSize)
        {
            createFormError = "Image size must not exceed 10 MB.";
            return;
        }

        try
        {
            newSpottingImage = await ReadSelectedImageAsync(args.File);
            createFormError = null;
        }
        catch (Exception exception) when (exception is IOException or JSException)
        {
            createFormError = "Could not read the selected image. Choose another image and try again.";
        }
    }

    private async Task SelectSightImage(InputFileChangeEventArgs args)
    {
        newSightImage = null;
        if (args.File.Size > MaxImageSize)
        {
            createFormError = "Cover image size must not exceed 10 MB.";
            return;
        }

        try
        {
            newSightImage = await ReadSelectedImageAsync(args.File);
            createFormError = null;
        }
        catch (Exception exception) when (exception is IOException or JSException)
        {
            createFormError = "Could not read the selected image. Choose another image and try again.";
        }
    }

    private void ToggleSpottingCoordinateFields()
    {
        if (isSubmittingCreate) return;

        CancelPendingLocationRequest();
        createFormError = null;
        spottingLocationHint = null;
        showSpottingCoordinateFields = !showSpottingCoordinateFields;
        if (!showSpottingCoordinateFields)
        {
            hasSpottingLocation = newSpottingLatitude.HasValue && newSpottingLongitude.HasValue;
        }
    }

    private void OnSpottingCoordinatesChanged()
    {
        CancelPendingLocationRequest();
        createFormError = null;
        spottingLocationHint = null;
    }

    private void OnSightCoordinatesChanged()
    {
        CancelPendingLocationRequest();
        createFormError = null;
        sightLocationHint = null;
    }

    private async Task PickMapLocationAsync(bool forSpotting)
    {
        if (isSubmittingCreate) return;

        CancelPendingLocationRequest();
        createFormError = null;
        isPickingSpottingLocation = forSpotting;
        isPickingLocation = true;
        showSpottingForm = false;
        showSightForm = false;

        try
        {
            await JS.InvokeVoidAsync("debrecenMap.pickLocation", dotNetRef);
        }
        catch (JSException)
        {
            isPickingLocation = false;
            showSpottingForm = forSpotting;
            showSightForm = !forSpotting;
            createFormError = "Could not start map location selection.";
        }
    }

    [JSInvokable]
    public void OnMapLocationSelected(double latitude, double longitude)
    {
        createFormError = null;

        if (isPickingSpottingLocation)
        {
            if (!IsWithinRange(latitude, MinSpottingLatitude, MaxSpottingLatitude) ||
                !IsWithinRange(longitude, MinSpottingLongitude, MaxSpottingLongitude))
            {
                newSpottingLatitude = null;
                newSpottingLongitude = null;
                hasSpottingLocation = false;
                spottingLocationHint = "Choose a location within the supported Debrecen area.";
                showSpottingForm = true;
                isPickingLocation = false;
                StateHasChanged();
                return;
            }

            newSpottingLatitude = latitude;
            newSpottingLongitude = longitude;
            hasSpottingLocation = true;
            showSpottingCoordinateFields = false;
            spottingLocationHint = "Location selected from the map.";
            showSpottingForm = true;
        }
        else
        {
            if (!IsWithinRange(latitude, MinSightLatitude, MaxSightLatitude) ||
                !IsWithinRange(longitude, MinSightLongitude, MaxSightLongitude))
            {
                newSightLatitude = null;
                newSightLongitude = null;
                sightLocationHint = "Choose a location within the supported area.";
                showSightForm = true;
                isPickingLocation = false;
                StateHasChanged();
                return;
            }

            newSightLatitude = latitude;
            newSightLongitude = longitude;
            sightLocationHint = "Location selected from the map.";
            showSightForm = true;
        }

        isPickingLocation = false;
        StateHasChanged();
    }

    private async Task CancelLocationSelectionAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("debrecenMap.cancelLocationSelection");
        }
        catch (JSException)
        {
            createFormError = "Could not cancel map location selection.";
        }
        finally
        {
            isPickingLocation = false;
            showSpottingForm = isPickingSpottingLocation;
            showSightForm = !isPickingSpottingLocation;
        }
    }

    private async Task SubmitSpottingAsync()
    {
        if (isSubmittingCreate) return;

        if (newSpottingLatitude is not double latitude ||
            !IsWithinRange(latitude, MinSpottingLatitude, MaxSpottingLatitude) ||
            newSpottingLongitude is not double longitude ||
            !IsWithinRange(longitude, MinSpottingLongitude, MaxSpottingLongitude))
        {
            createFormError = "Enter a valid Debrecen latitude and longitude.";
            return;
        }

        if (newSpottingImage is null)
        {
            createFormError = "Select an image for the spotting.";
            return;
        }

        isSubmittingCreate = true;
        createFormError = null;

        try
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(latitude.ToString(CultureInfo.InvariantCulture)), "Latitude");
            content.Add(new StringContent(longitude.ToString(CultureInfo.InvariantCulture)), "Longitude");
            content.Add(new StringContent(newSpottingDescription), "Description");
            content.Add(CreateImageContent(newSpottingImage), "image", newSpottingImage.Name);

            using var response = await Http.PostAsync("api/spottings", content);
            if (!response.IsSuccessStatusCode)
            {
                createFormError = await response.ReadErrorMessageAsync("Could not create the spotting.");
                return;
            }

            var createdSpotting = await response.Content.ReadFromJsonAsync<SpottingResponseDto>();
            if (createdSpotting is null ||
                createdSpotting.Id <= 0 ||
                !IsWithinRange(createdSpotting.Latitude, MinSpottingLatitude, MaxSpottingLatitude) ||
                !IsWithinRange(createdSpotting.Longitude, MinSpottingLongitude, MaxSpottingLongitude) ||
                string.IsNullOrWhiteSpace(createdSpotting.ImagePath))
            {
                HandleInvalidCreateResponse("spotting", ResetSpottingFormData);
                return;
            }

            spottings.Add(createdSpotting);
            ResetSpottingFormData();
            ResetCreateFormVisibility();
            await UpdateMapMarkersAsync("The item was created, but the map could not be updated. Reload the page to see it.");
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            createFormError = "Could not connect to the server.";
        }
        catch (JsonException)
        {
            HandleInvalidCreateResponse("spotting", ResetSpottingFormData);
        }
        finally
        {
            isSubmittingCreate = false;
        }
    }

    private async Task SubmitSightAsync()
    {
        if (isSubmittingCreate) return;

        if (string.IsNullOrWhiteSpace(newSightName) || string.IsNullOrWhiteSpace(newSightDescription))
        {
            createFormError = "Name and description are required.";
            return;
        }

        if (newSightLatitude is not double latitude ||
            !IsWithinRange(latitude, MinSightLatitude, MaxSightLatitude) ||
            newSightLongitude is not double longitude ||
            !IsWithinRange(longitude, MinSightLongitude, MaxSightLongitude))
        {
            createFormError = "Enter a valid latitude and longitude.";
            return;
        }

        if (newSightImage is null)
        {
            createFormError = "Select a cover image for the sight.";
            return;
        }

        isSubmittingCreate = true;
        createFormError = null;

        try
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(newSightName), "Name");
            content.Add(new StringContent(newSightDescription), "Description");
            content.Add(new StringContent(latitude.ToString(CultureInfo.InvariantCulture)), "Latitude");
            content.Add(new StringContent(longitude.ToString(CultureInfo.InvariantCulture)), "Longitude");
            content.Add(CreateImageContent(newSightImage), "image", newSightImage.Name);

            using var response = await Http.PostAsync("api/sights", content);
            if (!response.IsSuccessStatusCode)
            {
                createFormError = await response.ReadErrorMessageAsync("Could not create the sight.");
                return;
            }

            var createdSight = await response.Content.ReadFromJsonAsync<SightResponseDto>();
            if (createdSight is null ||
                createdSight.Id <= 0 ||
                !IsWithinRange(createdSight.Latitude, MinSightLatitude, MaxSightLatitude) ||
                !IsWithinRange(createdSight.Longitude, MinSightLongitude, MaxSightLongitude) ||
                (string.IsNullOrWhiteSpace(createdSight.CoverImagePath) &&
                 string.IsNullOrWhiteSpace(createdSight.ImagePath)))
            {
                HandleInvalidCreateResponse("sight", ResetSightFormData);
                return;
            }

            sights.Add(createdSight);
            ResetSightFormData();
            ResetCreateFormVisibility();
            await UpdateMapMarkersAsync("The item was created, but the map could not be updated. Reload the page to see it.");
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            createFormError = "Could not connect to the server.";
        }
        catch (JsonException)
        {
            HandleInvalidCreateResponse("sight", ResetSightFormData);
        }
        finally
        {
            isSubmittingCreate = false;
        }
    }

    private void ResetSpottingFormData()
    {
        newSpottingDescription = string.Empty;
        newSpottingLatitude = null;
        newSpottingLongitude = null;
        newSpottingImage = null;
        spottingLocationHint = null;
        showSpottingMapPicker = false;
        hasSpottingLocation = false;
        showSpottingCoordinateFields = false;
    }

    private void ResetSightFormData()
    {
        newSightName = string.Empty;
        newSightDescription = string.Empty;
        newSightLatitude = null;
        newSightLongitude = null;
        newSightImage = null;
        sightLocationHint = null;
    }

    private void HandleInvalidCreateResponse(string itemName, Action resetForm)
    {
        loadError = $"The {itemName} may have been created, but the server response was invalid. Reload the page before trying again.";
        resetForm();
        ResetCreateFormVisibility();
    }

    private async Task UpdateMapMarkersAsync(string errorMessage)
    {
        try
        {
            await JS.InvokeVoidAsync("debrecenMap.setMarkers", dotNetRef, BuildMapMarkers());
        }
        catch (JSException)
        {
            loadError = errorMessage;
        }
    }

    private static async Task<SelectedImage> ReadSelectedImageAsync(IBrowserFile image)
    {
        await using var imageStream = image.OpenReadStream(MaxImageSize);
        using var buffer = new MemoryStream();
        await imageStream.CopyToAsync(buffer);

        return new SelectedImage(buffer.ToArray(), image.Name, image.ContentType);
    }

    private static ByteArrayContent CreateImageContent(SelectedImage image)
    {
        var content = new ByteArrayContent(image.Data);
        if (!string.IsNullOrWhiteSpace(image.ContentType))
        {
            content.Headers.ContentType = new MediaTypeHeaderValue(image.ContentType);
        }
        return content;
    }

    private sealed record SelectedImage(byte[] Data, string Name, string ContentType);

    private static async Task<ByteArrayContent> CreateImageContentAsync(IBrowserFile image)
    {
        await using var imageStream = image.OpenReadStream(MaxImageSize);
        using var buffer = new MemoryStream();
        await imageStream.CopyToAsync(buffer);

        var content = new ByteArrayContent(buffer.ToArray());
        if (!string.IsNullOrWhiteSpace(image.ContentType))
        {
            content.Headers.ContentType = new MediaTypeHeaderValue(image.ContentType);
        }
        return content;
    }
}