using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using OpenFace.NET.Detection;
using OpenFace.NET.Models;
using OpenFace.NET.Recognition;

namespace OpenFace.NET.WPF;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private string? _currentImagePath;
    private IFaceDetector? _faceDetector;
    private IFaceRecognizer? _faceRecognizer;
    private FaceDetectionResult[]? _lastDetectionResults;

    public MainWindow()
    {
        InitializeComponent();
        InitializeAsync();
    }

    private async void InitializeAsync()
    {
        try
        {
            StatusText.Text = "Initializing model manager...";

            var modelsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "models");
            var modelManager = new ModelManager(modelsDir);

            // Download default models if not present
            await modelManager.EnsureDefaultModelsAsync();

            // Initialize detectors
            var retinaFacePath = modelManager.GetModelPath(DefaultModels.RetinaFace.Id);
            var arcFacePath = modelManager.GetModelPath(DefaultModels.ArcFace.Id);

            _faceDetector = new RetinaFaceDetector(retinaFacePath);
            _faceRecognizer = new ArcFaceRecognizer(arcFacePath);

            StatusText.Text = "Ready. Load an image to begin.";
            LoadImageButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Initialization failed: {ex.Message}";
            MessageBox.Show($"Failed to initialize: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadImageButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp|All Files|*.*",
            Title = "Select an Image"
        };

        if (dialog.ShowDialog() == true)
        {
            _currentImagePath = dialog.FileName;
            LoadImage(_currentImagePath);
            DetectButton.IsEnabled = true;
            RecognizeButton.IsEnabled = false;
            DetectionResults.Text = "";
            RecognitionResults.Text = "";
        }
    }

    private void LoadImage(string path)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(path);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        bitmap.Freeze();

        ImageDisplay.Source = bitmap;
        StatusText.Text = $"Loaded: {Path.GetFileName(path)}";
    }

    private async void DetectButton_Click(object sender, RoutedEventArgs e)
    {
        if (_faceDetector == null || string.IsNullOrEmpty(_currentImagePath))
        {
            MessageBox.Show("Please load an image first.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            DetectButton.IsEnabled = false;
            StatusText.Text = "Detecting faces...";

            _lastDetectionResults = await _faceDetector.DetectAsync(_currentImagePath);

            DetectionResults.Text = $"Found {_lastDetectionResults.Length} face(s):\n";
            for (var i = 0; i < _lastDetectionResults.Length; i++)
            {
                var face = _lastDetectionResults[i];
                DetectionResults.Text += $"  Face {i + 1}: Conf={face.Confidence:F2}, " +
                    $"Box=[{face.Rect.X:F0},{face.Rect.Y:F0},{face.Rect.Width:F0}x{face.Rect.Height:F0}]\n";
            }

            RecognizeButton.IsEnabled = _lastDetectionResults.Length > 0;
            StatusText.Text = $"Detection complete. Found {_lastDetectionResults.Length} face(s).";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Detection failed: {ex.Message}";
            MessageBox.Show($"Detection failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            DetectButton.IsEnabled = true;
        }
    }

    private async void RecognizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_faceRecognizer == null || string.IsNullOrEmpty(_currentImagePath) || _lastDetectionResults == null)
        {
            MessageBox.Show("Please detect faces first.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            RecognizeButton.IsEnabled = false;
            StatusText.Text = "Recognizing faces...";

            // For demo, we'll just extract embedding for the first face
            // In a real app, you'd crop the face region first
            var embedding = await _faceRecognizer.ExtractAsync(_currentImagePath);

            RecognitionResults.Text = $"Embedding extracted: {embedding.Length} dimensions\n";
            RecognitionResults.Text += $"First 5 values: [{string.Join(", ", embedding.Take(5).Select(v => v.ToString("F4")))}...]\n";
            RecognitionResults.Text += "\nNote: Register faces to enable recognition matching.";

            StatusText.Text = "Recognition complete.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Recognition failed: {ex.Message}";
            MessageBox.Show($"Recognition failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            RecognizeButton.IsEnabled = true;
        }
    }
}