/**
 * Downloads or returns the HTML content of the current page
 * @param {string} [filename] - Optional filename to save HTML to
 * @returns {Promise<string>} - HTML content or success message
 */
async function downloadHtml(filename = null) {
    try {
        // Check if we have an active page
        if (!window.location) {
            throw new Error('No active page found. Please navigate to a URL first.');
        }

        // Get the complete HTML of the page
        const htmlContent = document.documentElement.outerHTML;

        if (!htmlContent || htmlContent.length === 0) {
            throw new Error('Failed to retrieve HTML content - page appears to be empty');
        }

        // If filename is provided, save to file
        if (filename) {
            // Validate filename
            if (typeof filename !== 'string' || filename.trim() === '') {
                throw new Error('Invalid filename provided. Filename must be a non-empty string.');
            }

            // Ensure filename has .html extension
            const finalFilename = filename.endsWith('.html') ? filename : `${filename}.html`;

            // Create a blob and download link
            const blob = new Blob([htmlContent], { type: 'text/html' });
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = finalFilename;

            // Trigger download
            document.body.appendChild(a);
            a.click();
            document.body.removeChild(a);
            window.URL.revokeObjectURL(url);

            return {
                success: true,
                message: `HTML successfully saved to ${finalFilename}`,
                filename: finalFilename,
                size: htmlContent.length,
                url: window.location.href
            };
        } else {
            // Return HTML content with metadata
            return {
                success: true,
                html: htmlContent,
                size: htmlContent.length,
                url: window.location.href,
                title: document.title
            };
        }
    } catch (error) {
        // Comprehensive error handling
        return {
            success: false,
            error: error.message || 'Unknown error occurred',
            errorType: error.name || 'Error',
            url: window.location ? window.location.href : 'No URL available',
            timestamp: new Date().toISOString()
        };
    }
}

// Export for use in other scripts
if (typeof module !== 'undefined' && module.exports) {
    module.exports = downloadHtml;
}

// Make available globally in browser
if (typeof window !== 'undefined') {
    window.downloadHtml = downloadHtml;
}