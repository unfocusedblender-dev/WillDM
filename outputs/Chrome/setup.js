document.querySelector('#open').onclick=()=>chrome.tabs.create({url:'chrome://settings/downloads'})
document.querySelector('#skip').onclick=()=>window.close()
